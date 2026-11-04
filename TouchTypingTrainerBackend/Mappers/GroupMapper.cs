using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to Group entities.
    /// </summary>
    public static class GroupMapper
    {
        /// <summary>
        /// Maps group.
        /// </summary>
        /// <param name="dr">A reader.</param>
        /// <returns>Mapped group.</returns>
        public static Group Map(DbDataReader dr)
        {
            return new Group
            {
                Id = dr.GetInt32(dr.GetOrdinal("Group_UID")),
                Name = dr.GetString(dr.GetOrdinal("Name"))
            };
        }
    }
}
