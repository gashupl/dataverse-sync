using Microsoft.Xrm.Sdk;
using Pg.DataverseSync.Engine.Application.Data;
using Pg.DataverseSync.Engine.Target;

namespace Pg.DataverseSync.Engine.Application
{
    public class TargetRecordFactory : ITargetRecordFactory
    {
        private readonly IMetadataRepository _metadataRepository;
        private readonly Dictionary<string, HashSet<string>> _columnsCache = new(StringComparer.OrdinalIgnoreCase);

        public TargetRecordFactory(IMetadataRepository metadataRepository)
        {
            ArgumentNullException.ThrowIfNull(metadataRepository);
            _metadataRepository = metadataRepository;
        }

        public TargetRecord CreateForInsert(Entity entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var tableName = entity.LogicalName;
            var record = new TargetRecord(tableName);

            var columnNames = _metadataRepository.GetColumns(tableName).Select(c => c.Name).ToList();

            foreach (var attribute in entity.Attributes)
            {
                if (!columnNames.Contains(attribute.Key))
                {
                    continue;
                }

                record.AddColumn(attribute.Key, DataverseValueConverter.Convert(attribute.Value));
            }

            return record;
        }

        public TargetRecord CreateForUpdate(Entity entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var tableName = entity.LogicalName;
            var record = new TargetRecord(tableName);

            var columnNames = _metadataRepository.GetColumns(tableName).Select(c => c.Name).ToList(); 
            var primaryKeyName = $"{tableName}id";

            foreach (var attribute in entity.Attributes)
            {
                if (!columnNames.Contains(attribute.Key))
                {
                    continue;
                }

                var isPrimaryKey = string.Equals(attribute.Key, primaryKeyName, StringComparison.OrdinalIgnoreCase);
                record.AddColumn(attribute.Key, DataverseValueConverter.Convert(attribute.Value), isPrimaryKey);
            }

            return record;
        }

        public TargetRecord CreateForDelete(EntityReference entityReference)
        {
            ArgumentNullException.ThrowIfNull(entityReference);

            var tableName = entityReference.LogicalName;
            var record = new TargetRecord(tableName);

            record.AddColumn($"{tableName}id", entityReference.Id, isPrimaryKey: true);

            return record;
        }

    }
}
