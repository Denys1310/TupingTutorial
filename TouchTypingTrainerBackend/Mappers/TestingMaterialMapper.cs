using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to TestingMaterial entities.
    /// </summary>
    public static class TestingMaterialMapper
    {
        /// <summary>
        /// Maps testing material.
        /// </summary>
        /// <param name="dr">A reader.</param>
        /// <returns>Mapped testing material.</returns>
        public static TestingMaterial Map(DbDataReader dr)
        {
            return new TestingMaterial
            {
                Id = dr.GetInt32(dr.GetOrdinal("TestingMaterial_UID")),
                Text = dr.GetString(dr.GetOrdinal("Text"))
            };
        }
    }
}
