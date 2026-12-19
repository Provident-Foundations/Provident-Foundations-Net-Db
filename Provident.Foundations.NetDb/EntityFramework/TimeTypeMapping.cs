using Microsoft.EntityFrameworkCore.Storage;
using Provident.Foundations.Common;

namespace Provident.Foundations.NetDb.EntityFramework
{
    /// <summary>
    /// Represents a relational type mapping for <see cref="Time"/> instances.
    /// </summary>
    public sealed class TimeTypeMapping : RelationalTypeMapping<Time>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TimeTypeMapping"/> class.
        /// </summary>
        public TimeTypeMapping() : base("Time", typeof(Foundations.Common.Time),
            System.Data.DbType.Time, true, 8, true)
        {

        }

        /// <summary>
        /// Creates a copy of the mapping.
        /// </summary>
        /// <param name="parameters"></param>
        /// <returns></returns>
        protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters)
        {
            return new TimeTypeMapping();
        }
    }
}
