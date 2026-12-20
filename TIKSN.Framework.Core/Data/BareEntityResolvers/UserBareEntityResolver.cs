using LanguageExt;

namespace TIKSN.Data.BareEntityResolvers;

public class UserBareEntityResolver<TEntity, TEntityIdentity, TUserIdentity>
    : IBareEntityResolver<TEntity, UserEntity<TEntityIdentity, TUserIdentity>, TEntityIdentity>
    where TEntity : IUserEntity<TEntityIdentity, TUserIdentity>
    where TEntityIdentity : IEquatable<TEntityIdentity>
    where TUserIdentity : IEquatable<TUserIdentity>
{
    private readonly IQueryRepository<TEntity, TEntityIdentity> queryRepository;

    public UserBareEntityResolver(
        IQueryRepository<TEntity, TEntityIdentity> queryRepository)
        => this.queryRepository = queryRepository ?? throw new ArgumentNullException(nameof(queryRepository));

    public async Task<Option<UserEntity<TEntityIdentity, TUserIdentity>>> ResolveAsync(
        TEntityIdentity id,
        CancellationToken cancellationToken)
    {
        var entity = await this.queryRepository.GetOrNoneAsync(id, cancellationToken).ConfigureAwait(false);

        return entity.Match(
            Some: e => new UserEntity<TEntityIdentity, TUserIdentity>(e.ID, e.UserID),
            None: () => Option<UserEntity<TEntityIdentity, TUserIdentity>>.None);
    }
}
