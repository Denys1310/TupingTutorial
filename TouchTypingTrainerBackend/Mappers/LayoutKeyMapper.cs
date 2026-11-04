using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to LayoutKey entities.
    /// </summary>
    public static class LayoutKeyMapper
    {
        /// <summary>
        /// Maps a layout key.
        /// </summary>
        /// <param name="dr">A reader.</param>
        public static LayoutKey Map(DbDataReader dr)
        {
            return new LayoutKey
            {
                Index = dr.GetInt32(dr.GetOrdinal("KeyFID")),
                Value = dr.GetString(dr.GetOrdinal("Value")).Trim()[0],
                ShiftValue = dr.GetString(dr.GetOrdinal("ShiftValue")).Trim()[0]
            };
        }
    }
}
