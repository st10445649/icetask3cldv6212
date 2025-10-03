using System;
using Azure.Data.Tables;
using Azure;
using Azure.Storage.Queues.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;


namespace QueueFunctionOne;

    public class SightingHandler
    {
        private readonly TableServiceClient _tableServiceClient;
        private const string TableName = "sighting";

        public SightingHandler(TableServiceClient tableServiceClient)
        {
            _tableServiceClient = tableServiceClient;
        }

        [Function("SightingHandler")]
    
        public async Task Run(
        [QueueTrigger("sightings", Connection = "StorageConnection")] string queueMessage, FunctionContext context)
    {
            var log = context.GetLogger<SightingHandler>();
            log.LogInformation("Received queue message: {msg}", queueMessage);

            //expected format : Name : Bird: Location

            var parts = queueMessage.Split('!', StringSplitOptions.TrimEntries);
            if (parts.Length != 3 || string.IsNullOrWhiteSpace(parts[0]) ||
                string.IsNullOrWhiteSpace(parts[1]) || string.IsNullOrWhiteSpace(parts[2]))
            {
                throw new FormatException($"Invalid message format. expected 'Name:Bird:Location'. Got '{queueMessage}'");
            }

            var (name, bird, location) = (parts[0], parts[1], parts[2]);

            var tableClient = _tableServiceClient.GetTableClient(TableName);
            await tableClient.CreateIfNotExistsAsync();

            var entity = new SightingEntity(
                partitionKey: bird, rowKey: Guid.NewGuid().ToString("N"))
            {
                Name = name,
                Bird = bird,
                Location = location,
                SeenAtUtc = DateTimeOffset.UtcNow,
            };

            await tableClient.AddEntityAsync(entity);
            log.LogInformation("Inserted entity: PK {pk}, RK {rk}, Name{name}, Bird{bird}, location{loc}",
                entity.PartitionKey, entity.RowKey, name, bird, location);

        }
    }

    public class SightingEntity : ITableEntity
    {
        public SightingEntity() { }
        public SightingEntity(string partitionKey, string rowKey)
        {
            PartitionKey = partitionKey;
            RowKey = rowKey;
        }

        public string Name { get; set; } = default!;
        public string Bird { get; set; } = default!;
        public string Location { get; set; } = default!;
        public DateTimeOffset SeenAtUtc { get; set; }

        //ITableEntity members 
        public string PartitionKey { get; set; } = default!;
        public string RowKey { get; set; } = default!;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }
    }
