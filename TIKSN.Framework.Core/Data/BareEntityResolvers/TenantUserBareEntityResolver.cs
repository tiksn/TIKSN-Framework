using LanguageExt;

namespace TIKSN.Data.BareEntityResolvers;

public class TenantUserBareEntityResolver<TEntity, TEntityIdentity, TTenantIdentity, TUserIdentity>
    : IBareEntityResolver<TEntity, TenantUserEntity<TEntityIdentity, TTenantIdentity, TUserIdentity>, TEntityIdentity>
    where TEntity : ITenantEntity<TEntityIdentity, TTenantIdentity>, IUserEntity<TEntityIdentity, TUserIdentity>
    where TEntityIdentity : IEquatable<TEntityIdentity>
    where TTenantIdentity : IEquatable<TTenantIdentity>
    where TUserIdentity : IEquatable<TUserIdentity>
{
    private readonly IQueryRepository<TEntity, TEntityIdentity> queryRepository;

    public TenantUserBareEntityResolver(
        IQueryRepository<TEntity, TEntityIdentity> queryRepository)
        => this.queryRepository = queryRepository ?? throw new ArgumentNullException(nameof(queryRepository));

    public async Task<Option<TenantUserEntity<TEntityIdentity, TTenantIdentity, TUserIdentity>>> ResolveAsync(
        TEntityIdentity id,
        CancellationToken cancellationToken)
    {
        var entity = await this.queryRepository.GetOrNoneAsync(id, cancellationToken).ConfigureAwait(false);

        return entity.Match(
            Some: e =>
                new TenantUserEntity<TEntityIdentity, TTenantIdentity, TUserIdentity>(e.ID, e.TenantID, e.UserID),
            None: () => Option<TenantUserEntity<TEntityIdentity, TTenantIdentity, TUserIdentity>>.None);
    }
}
