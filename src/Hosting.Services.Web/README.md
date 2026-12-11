# Microsoft.Omex.Extensions.Hosting.Services.Web

This library configures Service Fabric Kestrel listeners for stateless web services (`BuildStatelessWebService<TStartup>`) and provides middleware for tracing and response headers.

## Request completion boundary (opt-in)

`RequestCompletionOptions.YieldBeforeResponseFinalization` adds an optional scheduling boundary between the end of the request pipeline and the server's response finalization. It is disabled by default. When it is disabled, the request pipeline is unchanged.

### Background

When a request awaits a deeply nested chain of asynchronous calls (for example `HttpClient` handlers, resilience pipelines and middleware) and the innermost operation completes, .NET normally runs each awaiting method's continuation inline on the thread that completed it. The chain then unwinds on one stack that keeps getting deeper. When the pipeline's task completes, the server continues on that same stack. For Kestrel, that work is response finalization, which flushes the rest of the response, ends the response body, and on HTTPS endpoints performs TLS encryption. Under stack pressure, finalization therefore starts on an already deep stack.

When the option is enabled, an outermost middleware runs before the Service Fabric reverse proxy middleware and the application's pipeline. After the rest of the pipeline completes, this middleware yields to the thread pool, so the server's continuation starts from a new work item with a fresh stack. The yield happens after success, failure and cancellation. Exceptions and cancellation propagate unchanged, and the execution context (`AsyncLocal` values, `IHttpContextAccessor`, `Activity.Current`) flows as usual.

### Enabling

The option is bound from the `OmexRequestCompletion` configuration section, so you can enable it for each service through configuration:

```json
{
  "OmexRequestCompletion": {
    "YieldBeforeResponseFinalization": true
  }
}
```

Any configuration source that provides the key `OmexRequestCompletion:YieldBeforeResponseFinalization` works. You can also enable the option in code:

```csharp
services.Configure<RequestCompletionOptions>(options => options.YieldBeforeResponseFinalization = true);
```

If you set the option in both configuration and code, the usual options ordering applies: the registration made later wins. The value is read once, when the request pipeline is built, so a change takes effect only after the web host restarts.

### Cost and limitations

- Each request queues one extra continuation on the thread pool. If the thread pool is saturated, finalization waits in the queue like any other work, which can add latency.
- The option only affects work that the server does after the pipeline's task completes. It doesn't affect writes made while the application is still running, such as streamed responses, explicit flushes or `HttpResponse.CompleteAsync`.
- The option reduces stack depth at one specific point. It doesn't prevent unbounded recursion, and it doesn't address unrelated failures such as native memory corruption.
- The option only applies to services built with `BuildStatelessWebService`.

### Rollout guidance

Enable the option for individual services and start with a canary, such as a subset of instances or a pre-production environment. Before rolling it out more widely, compare these signals with instances that don't have the setting:

- Request latency, especially the tail
- Thread pool queue length and thread count
- CPU usage
- Error rates
- Process crash rates
