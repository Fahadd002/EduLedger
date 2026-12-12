using Npgsql;
using System.Data;
using System.Data.Common;
using EduLedger.Application.Contracts;

namespace EduLedger.Infrastructure.Data;

public class SqlUtility : ISqlUtility
{
    private readonly DbConnection _connection;
    private readonly int _timeout;

    public SqlUtility(DbConnection connection, int timeout = 0)
    {
        _connection = connection;
        _timeout = timeout;
    }

    public virtual IDictionary<string, object> ExecuteStoredProcedure(string storedProcedureName,
        IDictionary<string, object>? parameters = null, IDictionary<string, Type>? outParameters = null)
    {
        var command = CreateCommand(storedProcedureName, parameters, outParameters);
        command = ConvertNullToDbNull(command);

        if (command.Connection!.State == ConnectionState.Closed)
            command.Connection.Open();

        using var transaction = command.Connection.BeginTransaction();
        command.Transaction = transaction;
        try
        {
            command.ExecuteNonQuery();
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return CopyOutParams(command, outParameters);
    }

    public virtual async Task<IDictionary<string, object>> ExecuteStoredProcedureAsync(string storedProcedureName,
        IDictionary<string, object>? parameters = null, IDictionary<string, Type>? outParameters = null)
    {
        var command = CreateCommand(storedProcedureName, parameters, outParameters);
        command = ConvertNullToDbNull(command);

        if (command.Connection!.State == ConnectionState.Closed)
            await command.Connection.OpenAsync();

        await using var transaction = await command.Connection.BeginTransactionAsync();
        command.Transaction = transaction;
        try
        {
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return CopyOutParams(command, outParameters);
    }

    public virtual async Task<(IList<TReturn> result, IDictionary<string, object> outValues)>
        QueryWithStoredProcedureAsync<TReturn>(string storedProcedureName,
        IDictionary<string, object>? parameters = null, IDictionary<string, Type>? outParameters = null)
        where TReturn : class, new()
    {
        var command = CreateCommand(storedProcedureName, parameters, outParameters);

        var connectionOpened = false;
        if (command.Connection!.State == ConnectionState.Closed)
        {
            await command.Connection.OpenAsync();
            connectionOpened = true;
        }

        IList<TReturn> result;
        try
        {
            result = await ExecuteQueryAsync<TReturn>(command);
        }
        finally
        {
            if (connectionOpened)
                await command.Connection.CloseAsync();
        }

        return (result, CopyOutParams(command, outParameters));
    }

    public virtual async Task<TReturn> ExecuteScalarAsync<TReturn>(string storedProcedureName,
        IDictionary<string, object>? parameters = null)
    {
        var command = CreateCommand(storedProcedureName, parameters);

        var connectionOpened = false;
        if (command.Connection!.State == ConnectionState.Closed)
        {
            await command.Connection.OpenAsync();
            connectionOpened = true;
        }

        try
        {
            return await ExecuteScalarAsyncInternal<TReturn>(command);
        }
        finally
        {
            if (connectionOpened)
                await command.Connection.CloseAsync();
        }
    }

    private DbCommand CreateCommand(string storedProcedureName,
        IDictionary<string, object>? parameters = null,
        IDictionary<string, Type>? outParameters = null)
    {
        var command = _connection.CreateCommand();
        command.CommandText = storedProcedureName;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandTimeout = _timeout;

        if (parameters != null)
        {
            foreach (var item in parameters)
                command.Parameters.Add(new NpgsqlParameter(item.Key, item.Value ?? DBNull.Value));
        }

        if (outParameters != null)
        {
            foreach (var item in outParameters)
            {
                var p = new NpgsqlParameter(item.Key, GetDbTypeFromType(item.Value))
                {
                    Direction = ParameterDirection.Output
                };
                command.Parameters.Add(p);
            }
        }

        return command;
    }

    private static DbType GetDbTypeFromType(Type type)
    {
        if (type == typeof(int) || type == typeof(uint) || type == typeof(short) || type == typeof(ushort)) return DbType.Int32;
        if (type == typeof(long) || type == typeof(ulong)) return DbType.Int64;
        if (type == typeof(double) || type == typeof(decimal)) return DbType.Decimal;
        if (type == typeof(DateTime)) return DbType.DateTime;
        if (type == typeof(bool)) return DbType.Boolean;
        if (type == typeof(Guid)) return DbType.Guid;
        return DbType.String;
    }

    private static async Task<IList<TReturn>> ExecuteQueryAsync<TReturn>(DbCommand command)
    {
        var reader = await command.ExecuteReaderAsync();
        var result = new List<TReturn>();

        while (await reader.ReadAsync())
        {
            var type = typeof(TReturn);
            var constructor = type.GetConstructor(Type.EmptyTypes)
                ?? throw new InvalidOperationException("An empty constructor is required for the return type");
            var instance = (TReturn)constructor.Invoke(null);

            for (var i = 0; i < reader.FieldCount; i++)
            {
                var property = type.GetProperty(reader.GetName(i));
                if (property is null) continue;
                var value = reader.GetValue(i);
                if (value is DBNull) { property.SetValue(instance, null); continue; }
                property.SetValue(instance, value is decimal && property.PropertyType == typeof(double) ? Convert.ToDouble(value) : value);
            }

            result.Add(instance);
        }

        return result;
    }

    private static async Task<TReturn> ExecuteScalarAsyncInternal<TReturn>(DbCommand command)
    {
        command = ConvertNullToDbNull(command);
        if (command.Connection!.State != ConnectionState.Open)
            command.Connection.Open();

        var result = await command.ExecuteScalarAsync();
        if (result is null || result is DBNull) return default!;
        return (TReturn)result;
    }

    private static DbCommand ConvertNullToDbNull(DbCommand command)
    {
        for (int i = 0; i < command.Parameters.Count; i++)
        {
            command.Parameters[i].Value ??= DBNull.Value;
        }
        return command;
    }

    private static IDictionary<string, object> CopyOutParams(DbCommand command, IDictionary<string, Type>? outParameters)
    {
        var result = new Dictionary<string, object>();
        if (outParameters == null) return result;
        foreach (var item in outParameters)
            result[item.Key] = command.Parameters[item.Key].Value ?? DBNull.Value;
        return result;
    }
}