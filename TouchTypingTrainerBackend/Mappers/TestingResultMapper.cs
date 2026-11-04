using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to TestingResult entities.
    /// </summary>
    public static class TestingResultMapper
    {
        /// <summary>
        /// Maps testing result.
        /// </summary>
        /// <param name="dr">A reader.</param>
        public static TestingResult Map(DbDataReader dr)
        {
            return new TestingResult
            {
                Id = dr.GetInt32(dr.GetOrdinal("UserResult_UID")),
                Accuracy = dr.GetFloat(dr.GetOrdinal("Accuracy")),
                Speed = dr.GetInt32(dr.GetOrdinal("Speed")),
                CreatedAt = dr.GetFieldValue<DateOnly>(dr.GetOrdinal("CreatedAt"))
            };
        }
    }
}
