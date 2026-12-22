using CareDesk.DataAccess.Context;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace CareDesk.DataAccess.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly IDbConnectionFactory _connectionFactory; 
        private IDbConnection? _connection;
        private IDbTransaction? _transaction;
        private bool _disposed;
        public UnitOfWork(IDbConnectionFactory connectionFactory)
        {
            ArgumentNullException.ThrowIfNull(connectionFactory);
            _connectionFactory = connectionFactory;
        }
        public IDbConnection Connection
        {
            get
            {
                ObjectDisposedException.ThrowIf(_disposed, this);

                if (_connection is null)
                {
                    _connection = _connectionFactory.CreateConnection();
                }

                if (_connection.State != ConnectionState.Open)
                {
                    _connection.Open();
                }

                return _connection;
            }
        }
        public IDbTransaction? Transaction => _transaction;

        public void BeginTransaction()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_transaction is not null)
            {
                throw new InvalidOperationException("Zaten aktif bir veritabanı işlemi (transaction) bulunuyor.");
            }

            _transaction = Connection.BeginTransaction();
        }
        public void Commit()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_transaction is null)
            {
                throw new InvalidOperationException("Onaylanacak (Commit) aktif bir veritabanı işlemi bulunamadı.");
            }

            try
            {
                _transaction.Commit();
            }
            catch
            {
                _transaction.Rollback();
                throw;
            }
            finally
            {
                _transaction.Dispose();
                _transaction = null;
            }
        }

        public void Rollback()
        {
            if (_transaction is null)
            {
                return;
            }

            try
            {
                _transaction.Rollback();
            }
            finally
            {
                _transaction.Dispose();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _transaction?.Dispose();
            _transaction = null;

            _connection?.Dispose();
            _connection = null;

            _disposed = true;
        }
    }
}
