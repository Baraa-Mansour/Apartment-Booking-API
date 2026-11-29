using DAL.Models;


namespace DAL.Interfaces
{
    public interface IRefreshTokenRepo
    {
        public Task AddRefreshTokenAsync(RefreshToken token);
        public Task RevokeAllRefreshTokensAsync(int userId);
        public Task BeginTransactionAsync();
        public Task CommitTransactionAsync();
        public Task RollbackTransactionAsync();
    }
}
