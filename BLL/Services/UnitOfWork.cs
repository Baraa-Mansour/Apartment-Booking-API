using BLL.Interfaces;
using DAL.Data;
using Microsoft.EntityFrameworkCore.Storage;


namespace BLL.Services
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApartmentBookingContext _dbContext;
        private IDbContextTransaction? _dbTransaction;

        public UnitOfWork(ApartmentBookingContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task BeginTransactionAsync()
        {
            if( _dbTransaction != null )
                throw new InvalidOperationException("A transaction is already active");

            _dbTransaction = await _dbContext.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            if (_dbTransaction == null)
                throw new InvalidOperationException("No active transaction");

            await _dbTransaction.CommitAsync();
            await _dbTransaction.DisposeAsync();
            _dbTransaction = null;
        }

        public async Task RollbackTransactionAsync()
        {
            if (_dbTransaction == null)
                throw new InvalidOperationException("No active transaction");

            await _dbTransaction.RollbackAsync();
            await _dbTransaction.DisposeAsync();
            _dbTransaction = null;
        }
    }
}
