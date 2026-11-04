using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to Layout entities.
    /// </summary>
    public static class LayoutMapper
    {
        /// <summary>
        /// Maps a layout.
        /// </summary>
        /// <param name="dr">A reader.</param>
        public static Layout Map(DbDataReader dr)
        {
            return new Layout()
            {
                LayoutId = dr.GetInt32(dr.GetOrdinal("Layout_UID")),
                Name = dr.GetString(dr.GetOrdinal("Name"))
            };
        }
    }
}
