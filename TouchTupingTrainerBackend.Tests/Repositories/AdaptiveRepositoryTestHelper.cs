using System.Data;

namespace TouchTupingTrainerBackend.Tests.Repositories
{
    internal static class AdaptiveRepositoryTestHelper
    {
        internal static DbDataReader CreateReader(int rowCount, params (string Name, Type Type, object Value)[] columns)
        {
            var table = new DataTable();
            foreach (var column in columns)
            {
                table.Columns.Add(column.Name, column.Type);
            }

            for (int i = 0; i < rowCount; i++)
            {
                table.Rows.Add(columns.Select(c => c.Value).ToArray());
            }

            return table.CreateDataReader();
        }

        internal static void AssertParameter(SqlParameter[] parameters, string name, SqlDbType type,
            object value, int size = 0, byte precision = 0, byte scale = 0)
        {
            var parameter = Assert.Single(parameters, p => p.ParameterName == name);
            Assert.Equal(type, parameter.SqlDbType);
            Assert.Equal(value, parameter.Value);
            if (type == SqlDbType.NVarChar)
            {
                Assert.Equal(size, parameter.Size);
            }
            if (type == SqlDbType.Decimal)
            {
                Assert.Equal(precision, parameter.Precision);
            }
            if (type == SqlDbType.Decimal || type == SqlDbType.DateTime2)
            {
                Assert.Equal(scale, parameter.Scale);
            }
        }
    }
}
