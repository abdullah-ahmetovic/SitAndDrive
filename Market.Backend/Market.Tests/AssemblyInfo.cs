// The integration tests share one host startup and one in-memory database,
// so test classes run one after another.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
