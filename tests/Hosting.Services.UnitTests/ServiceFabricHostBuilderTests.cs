// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Fabric;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Omex.Extensions.Abstractions;
using Microsoft.Omex.Extensions.Abstractions.Accessors;
using Microsoft.ServiceFabric.Data;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ServiceFabric.Mocks;

namespace Microsoft.Omex.Extensions.Hosting.Services.UnitTests
{
	[TestClass]
	public class ServiceFabricHostBuilderTests
	{
		[TestMethod]
		public void AddServiceAction_UsingTypeForStateless_RegisterInstance()
		{
			HostBuilder hostBuilder = new();
			new ServiceFabricHostBuilder<OmexStatelessService, StatelessServiceContext>(hostBuilder)
				.AddServiceAction<TestServiceAction<OmexStatelessService>>();

			IServiceAction<OmexStatelessService> resolvedAction = hostBuilder
				.Build()
				.Services.GetRequiredService<IServiceAction<OmexStatelessService>>();

			Assert.IsNotNull(resolvedAction);
		}

		[TestMethod]
		public void AddServiceAction_UsingTypeForStateful_RegisterInstance()
		{
			HostBuilder hostBuilder = new();
			new ServiceFabricHostBuilder<OmexStatefulService, StatefulServiceContext>(hostBuilder)
				.AddServiceAction<TestServiceAction<OmexStatefulService>>();

			IServiceAction<OmexStatefulService> resolvedAction = hostBuilder
				.Build()
				.Services.GetRequiredService<IServiceAction<OmexStatefulService>>();

			Assert.IsNotNull(resolvedAction);
		}

		[TestMethod]
		public void AddServiceAction_UsingObject_RegisterInstance()
		{
			IServiceAction<IServiceFabricService<ServiceContext>> serviceAction = new TestServiceAction<IServiceFabricService<ServiceContext>>();

			HostBuilder hostBuilder = new();
			new ServiceFabricHostBuilder<IServiceFabricService<ServiceContext>, ServiceContext>(hostBuilder).AddServiceAction(p => serviceAction);
			IServiceAction<IServiceFabricService<ServiceContext>> resolvedAction = hostBuilder
				.Build()
				.Services.GetRequiredService<IServiceAction<IServiceFabricService<ServiceContext>>>();

			Assert.AreEqual(serviceAction, resolvedAction);
		}

		[TestMethod]
		public async Task AddServiceAction_UsingFunc_RegisterInstance()
		{
			bool actionCalled = false;
			Task action(IServiceProvider provider, object c, CancellationToken t)
			{
				Assert.IsNotNull(provider);
				actionCalled = true;
				return Task.CompletedTask;
			}

			HostBuilder hostBuilder = new();
			new ServiceFabricHostBuilder<IServiceFabricService<ServiceContext>, ServiceContext>(hostBuilder).AddServiceAction(action);

			IServiceAction<IServiceFabricService<ServiceContext>> resolvedAction = hostBuilder
				.Build()
				.Services.GetRequiredService<IServiceAction<IServiceFabricService<ServiceContext>>>();

			await resolvedAction.RunAsync(new TestService(), CancellationToken.None).ConfigureAwait(false);

			Assert.IsTrue(actionCalled);
		}

		[TestMethod]
		public void AddServiceListener_UsingTypeForStateless_RegisterInstance()
		{
			HostBuilder hostBuilder = new();
			new ServiceFabricHostBuilder<OmexStatelessService, StatelessServiceContext>(hostBuilder)
				.AddServiceListener<TestListenerBuilder<OmexStatelessService>>();

			IListenerBuilder<OmexStatelessService> resolvedAction = hostBuilder
				.Build()
				.Services.GetRequiredService<IListenerBuilder<OmexStatelessService>>();

			Assert.IsNotNull(resolvedAction);
		}

		[TestMethod]
		public void AddServiceListener_UsingTypeForStateful_RegisterInstance()
		{
			HostBuilder hostBuilder = new();
			new ServiceFabricHostBuilder<OmexStatelessService, StatelessServiceContext>(hostBuilder)
				.AddServiceListener<TestListenerBuilder<OmexStatelessService>>();

			IListenerBuilder<OmexStatelessService> resolvedAction = hostBuilder
				.Build()
				.Services.GetRequiredService<IListenerBuilder<OmexStatelessService>>();

			Assert.IsNotNull(resolvedAction);
		}

		[TestMethod]
		public void AddServiceListener_UsingObject_RegisterInstance()
		{
			IListenerBuilder<IServiceFabricService<ServiceContext>> listenerBuilder = new TestListenerBuilder<IServiceFabricService<ServiceContext>>();

			HostBuilder hostBuilder = new();
			new ServiceFabricHostBuilder<IServiceFabricService<ServiceContext>, ServiceContext>(hostBuilder)
				.AddServiceListener(p => listenerBuilder);

			IListenerBuilder<IServiceFabricService<ServiceContext>> resolvedAction = hostBuilder
				.Build()
				.Services.GetRequiredService<IListenerBuilder<IServiceFabricService<ServiceContext>>>();

			Assert.AreSame(listenerBuilder, resolvedAction);
		}

		[TestMethod]
		public void AddServiceListener_UsingFunc_RegisterInstance()
		{
			ICommunicationListener listener = new TestCommunicationListener();
			ICommunicationListener listenerBuilder(IServiceProvider provider, object context) => listener;

			HostBuilder hostBuilder = new();
			new ServiceFabricHostBuilder<IServiceFabricService<ServiceContext>, ServiceContext>(hostBuilder)
				.AddServiceListener("testName", listenerBuilder);

			IListenerBuilder<IServiceFabricService<ServiceContext>> resolvedBuilder = hostBuilder
				.Build()
				.Services.GetRequiredService<IListenerBuilder<IServiceFabricService<ServiceContext>>>();

			ICommunicationListener resultedListener = resolvedBuilder.Build(new TestService());

			Assert.AreSame(listener, resultedListener);
		}

		[TestMethod]
		public void ConfigureServices_PropagatesTypesRegistration()
		{
			HostBuilder hostBuilder = new();

			new ServiceFabricHostBuilder<IServiceFabricService<ServiceContext>, ServiceContext>(hostBuilder)
				.ConfigureServices((context, collection) =>
				{
					collection.AddTransient<TestTypeToResolve>();
				});

			TestTypeToResolve obj = hostBuilder.Build().Services.GetRequiredService<TestTypeToResolve>();

			Assert.IsNotNull(obj);
		}

		[TestMethod]
		public void OmexStatefulService_Constructor_SetsOmexStateManagerWithUnknownRole()
		{
			StatefulServiceContext serviceContext = MockStatefulServiceContextFactory.Default;

			Accessor<StatefulServiceContext> contextAccessor = new();
			Accessor<IReliableStateManager> stateAccessor = new();
			Accessor<OmexStateManager> stateManagerAccessor = new();
			Accessor<IStatefulServicePartition> statefulServiceAccessor = new();

			OmexStatefulServiceRegistrator serviceRegistrator = new OmexStatefulServiceRegistrator(
			Options.Create(new ServiceRegistratorOptions()),
			contextAccessor,
			statefulServiceAccessor,
			stateAccessor,
			stateManagerAccessor,
			Enumerable.Empty<IListenerBuilder<OmexStatefulService>>(),
			Enumerable.Empty<IServiceAction<OmexStatefulService>>());

			OmexStatefulService service = new OmexStatefulService(serviceRegistrator, serviceContext);

			Assert.IsNotNull(service);

			Assert.AreEqual(serviceContext, ((IAccessor<StatefulServiceContext>)contextAccessor).Value);
			Assert.IsNotNull(((IAccessor<IReliableStateManager>)stateAccessor).Value);
			Assert.IsNotNull(((IAccessor<OmexStateManager>)stateManagerAccessor).Value);

			OmexStateManager stateManager = ((IAccessor<OmexStateManager>)stateManagerAccessor).Value;
			Assert.IsNotNull(stateManager);
			Assert.IsFalse(stateManager.IsReadable);
			Assert.IsFalse(stateManager.IsWritable);

		}

		private class TestTypeToResolve { }

		private sealed class TestService : IServiceFabricService<ServiceContext>
		{
			public ServiceContext Context => MockStatelessServiceContextFactory.Default;
		}

		private sealed class TestCommunicationListener : ICommunicationListener
		{
			public void Abort() => throw new NotSupportedException();

			public Task CloseAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

			public Task<string> OpenAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
		}

		private class TestListenerBuilder<TService> : IListenerBuilder<TService>
			where TService : IServiceFabricService<ServiceContext>
		{
			public string Name => "TestName";

			public ICommunicationListener Build(TService service) => new TestCommunicationListener();
		}

		private class TestServiceAction<TService> : IServiceAction<TService>
			where TService : IServiceFabricService<ServiceContext>
		{
			public Task RunAsync(TService service, CancellationToken cancellationToken) => Task.CompletedTask;
		}
	}
}
