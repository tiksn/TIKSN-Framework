using System.Collections.Concurrent;
using System.Reflection;
using LanguageExt;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using TIKSN.Integration.Messages.Commands;
using TIKSN.Integration.Messages.Queries;
using static LanguageExt.Prelude;

namespace TIKSN.Integration.Messages;

internal sealed class TenantRequestPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IServiceProvider serviceProvider;

    public TenantRequestPipelineBehavior(IServiceProvider serviceProvider) => this.serviceProvider =
        serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));

    public Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(next);

        var behaviorFactoryMaybe = TenantBehaviorFactories.GetOrAdd(
            request.GetType(),
            CreateTenantBehaviorFactory);

        return behaviorFactoryMaybe.Match(
            Some: behaviorFactory => behaviorFactory(this.serviceProvider)(request, next, cancellationToken),
            None: () => next(cancellationToken));
    }

    private static Option<TenantBehaviorFactory> CreateTenantBehaviorFactory(Type requestType) =>
        FindIdentityTypes(requestType).Map(x =>
            (TenantBehaviorFactory)CreateTenantBehaviorFactoryMethod
                .MakeGenericMethod(x.EntityIdentity, x.TenantIdentity)
                .Invoke(null, null)!);

    private static TenantBehaviorFactory CreateTypedTenantBehaviorFactory<TEntityIdentity, TTenantIdentity>()
        where TEntityIdentity : IEquatable<TEntityIdentity>
        where TTenantIdentity : IEquatable<TTenantIdentity> => serviceProvider =>
    {
        var behavior = ActivatorUtilities.CreateInstance<
            TenantRequestBehavior<TEntityIdentity, TTenantIdentity, TRequest, TResponse>>(serviceProvider);
        return behavior.Handle;
    };

    private static Option<(Type EntityIdentity, Type TenantIdentity)> FindIdentityTypes(Type requestType)
    {
        var identityTypes = requestType.GetInterfaces()
            .Where(@interface => @interface.IsGenericType)
            .Where(@interface =>
            {
                var genericTypeDefinition = @interface.GetGenericTypeDefinition();
                return genericTypeDefinition == TenantEntityCommandType ||
                    genericTypeDefinition == TenantEntityQueryType;
            })
            .Select(@interface => @interface.GetGenericArguments())
            .Select(typeArguments => (EntityIdentity: typeArguments[0], TenantIdentity: typeArguments[1]))
            .Distinct()
            .ToArray();

        return identityTypes.Length switch
        {
            1 => identityTypes[0],
            0 => None,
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
    private static readonly ConcurrentDictionary<Type, Option<TenantBehaviorFactory>> TenantBehaviorFactories = new();
    private static readonly Type TenantEntityCommandType = typeof(ITenantEntityCommand<,>);
    private static readonly Type TenantEntityQueryType = typeof(ITenantEntityQuery<,,>);
    private static readonly MethodInfo CreateTenantBehaviorFactoryMethod =
        typeof(TenantRequestPipelineBehavior<TRequest, TResponse>)
            .GetMethod(nameof(CreateTypedTenantBehaviorFactory), BindingFlags.NonPublic | BindingFlags.Static)!;
#pragma warning restore S3011
}
