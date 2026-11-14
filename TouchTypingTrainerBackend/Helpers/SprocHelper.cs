
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using System.Data;
using System.Data.Common;

namespace TouchTypingTrainerBackend.Helpers
{
    /// <summary>
    /// Helps repositories to deal with stored procedures.
    /// </summary>
    public class SprocHelper : IAsyncDisposable, ISprocHelper
    {
        /// <summary>
        /// Sql connection.
        /// </summary>
        private readonly SqlConnection _cnn;

        /// <summary>
        /// Sql command.
        /// </summary>
        private SqlCommand? _cd;

        /// <summary>
        /// Sql data reader.
        /// </summary>
        private SqlDataReader? _rd;

        /// <summary>
        /// DI constructor.
        /// </summary>
        /// <param name="connectionString">A connection string.</param>
        public SprocHelper(string connectionString)
        {
            _cnn = new SqlConnection(connectionString);
        }

        /// <inheritdoc />
        public Task<DbDataReader> ExecuteReaderAsync(string sprocName,
            SqlParameter[] parameters) => ExecuteReaderAsync(sprocName, parameters, CancellationToken.None);

        /// <inheritdoc />
        public async Task<DbDataReader> ExecuteReaderAsync(string sprocName,
            SqlParameter[] parameters, CancellationToken cancellationToken)
        {
            if (_cnn.State != ConnectionState.Open)
            {
                await _cnn.OpenAsync(cancellationToken);
            }

            _cd?.Dispose();
            _cd = _cnn.CreateCommand();
            _cd.CommandType = CommandType.StoredProcedure;
            _cd.CommandText = sprocName;

            if (parameters != null)
            {
                _cd.Parameters.AddRange(parameters);
            }

            _rd = await _cd.ExecuteReaderAsync(CommandBehavior.CloseConnection, cancellationToken);
            return _rd;
        }

        /// <inheritdoc />
        public async Task ExecuteNonQueryAsync(string sprocName,
            SqlParameter[] parameters)
        {
            if (_cnn.State != ConnectionState.Open)
            {
                await _cnn.OpenAsync();
            }

            _cd = _cnn.CreateCommand();
            _cd.CommandType = CommandType.StoredProcedure;
            _cd.CommandText = sprocName;

            if (parameters != null)
            {
                _cd.Parameters.AddRange(parameters);
            }

            await _cd.ExecuteNonQueryAsync();
            await _cnn.CloseAsync();
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (_rd != null)
            {
                await _rd.DisposeAsync();
            }

            if (_cd != null)
            {
                await _cd.DisposeAsync();
            }

            await _cnn.DisposeAsync();
        }
    }
}
