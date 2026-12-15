using System.Collections.Concurrent;
using System.Reflection;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using TIKSN.Integration.Messages.Commands;
using TIKSN.Integration.Messages.Queries;

namespace TIKSN.Integration.Messages;

internal sealed class TenantRequestPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IServiceProvider _serviceProvider;

    public TenantRequestPipelineBehavior(IServiceProvider serviceProvider) => this._serviceProvider =
        serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));

    public Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(next);

        var behaviorFactory = _tenantBehaviorFactories.GetOrAdd(
            request.GetType(),
            CreateTenantBehaviorFactory);
        var handler = behaviorFactory(this._serviceProvider);

        return handler(request, next, cancellationToken);
    }

    private static TenantBehaviorFactory CreateTenantBehaviorFactory(Type requestType)
    {
        var (entityIdentity, tenantIdentity) = FindIdentityTypes(requestType);
        return (TenantBehaviorFactory)_createTenantBehaviorFactoryMethod
            .MakeGenericMethod(entityIdentity, tenantIdentity)
            .Invoke(null, null)!;
    }

    private static TenantBehaviorFactory CreateTypedTenantBehaviorFactory<TEntityIdentity, TTenantIdentity>()
        where TEntityIdentity : IEquatable<TEntityIdentity>
        where TTenantIdentity : IEquatable<TTenantIdentity> => serviceProvider =>
    {
        var behavior = ActivatorUtilities.CreateInstance<
            TenantRequestBehavior<TEntityIdentity, TTenantIdentity, TRequest, TResponse>>(serviceProvider);
        return behavior.Handle;
    };

    private static (Type EntityIdentity, Type TenantIdentity) FindIdentityTypes(Type requestType)
    {
        var identityTypes = requestType.GetInterfaces()
            .Where(@interface => @interface.IsGenericType)
            .Where(@interface =>
            {
                var genericTypeDefinition = @interface.GetGenericTypeDefinition();
                return genericTypeDefinition == _tenantEntityCommandType ||
                    genericTypeDefinition == _tenantEntityQueryType;
            })
            .Select(@interface => @interface.GetGenericArguments())
            .Select(typeArguments => (EntityIdentity: typeArguments[0], TenantIdentity: typeArguments[1]))
            .Distinct()
            .ToArray();

        return identityTypes.Length switch
        {
            1 => identityTypes[0],
            0 => throw new InvalidOperationException("Request is not Tenant Command or Tenant Query"),
            _ => throw new InvalidOperationException(
                $"Request {requestType.FullName} implements tenant request interfaces with ambiguous identity types"),
        };
    }

    private delegate TenantBehaviorHandler TenantBehaviorFactory(IServiceProvider serviceProvider);

    private delegate Task<TResponse> TenantBehaviorHandler(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken);
#pragma warning disable S3011 // Reflection closes this factory with tenant interface identity types.
    private static readonly ConcurrentDictionary<Type, TenantBehaviorFactory> _tenantBehaviorFactories = new();
    private static readonly Type _tenantEntityCommandType = typeof(ITenantEntityCommand<,>);
    private static readonly Type _tenantEntityQueryType = typeof(ITenantEntityQuery<,,>);
    private static readonly MethodInfo _createTenantBehaviorFactoryMethod =
        typeof(TenantRequestPipelineBehavior<TRequest, TResponse>)
            .GetMethod(nameof(CreateTypedTenantBehaviorFactory), BindingFlags.NonPublic | BindingFlags.Static)!;
#pragma warning restore S3011
}
