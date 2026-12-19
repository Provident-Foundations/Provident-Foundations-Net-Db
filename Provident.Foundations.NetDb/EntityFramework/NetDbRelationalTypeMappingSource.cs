using Microsoft.EntityFrameworkCore.Storage;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Provides the type mapping for the NetDB system.
/// </summary>
public sealed class NetDbRelationalTypeMappingSource : RelationalTypeMappingSource
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="dependencies"></param>
    /// <param name="relationalDependencies"></param>
    public NetDbRelationalTypeMappingSource(TypeMappingSourceDependencies dependencies, RelationalTypeMappingSourceDependencies relationalDependencies) : base(dependencies, relationalDependencies)
    {
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="mappingInfo"></param>
    /// <returns></returns>
    protected override RelationalTypeMapping? FindMapping(in RelationalTypeMappingInfo mappingInfo)
    {
        RelationalTypeMapping? typeMapping = null;

        System.Diagnostics.Debug.WriteLine(mappingInfo.ClrType.ToString());
        try
        {
            typeMapping = base.FindMapping(mappingInfo);
        }
        catch (Exception ex)
        {
            typeMapping = null;
        }

        if (typeMapping is null)
        {
            switch(mappingInfo.ClrType)
            {
                case Type clrType when clrType == typeof(Boolean):
                    typeMapping = new BoolTypeMapping("boolean");
                    break;

                case Type clrType when clrType == typeof(byte):
                    typeMapping = new ByteTypeMapping("byte");
                    break;

                case Type clrType when clrType == typeof(short):
                    typeMapping = new ShortTypeMapping("smallint");
                    break;

                case Type clrType when clrType == typeof(int):
                    typeMapping = new IntTypeMapping("integer");
                    break;

                case Type clrType when clrType == typeof(long):
                    typeMapping = new LongTypeMapping("bigint");
                    break;

                case Type clrType when clrType == typeof(DateTime):
                    typeMapping = new DateTimeTypeMapping("datetime");
                    break;

                case Type clrType when clrType == typeof(DateOnly):
                    typeMapping = new DateOnlyTypeMapping("date");
                    break;

                case Type clrType when clrType == typeof(TimeOnly):
                    typeMapping = new TimeOnlyTypeMapping("time");
                    break;

                case Type clrType when clrType == typeof(string):
                    typeMapping = new StringTypeMapping("varchar", System.Data.DbType.String);
                    break;

                case Type clrType when clrType == typeof(Foundations.Common.Time):
                    typeMapping = new TimeTypeMapping();
                    break;

                case Type clrType when clrType == typeof(DateTimeOffset):
                    typeMapping = new DateTimeOffsetTypeMapping("datetimeoffset");
                    break;

                default:
                    System.Diagnostics.Debug.WriteLine(mappingInfo.ClrType.ToString());
                    break;
            }
            
        }
        return typeMapping;
            
    }
}