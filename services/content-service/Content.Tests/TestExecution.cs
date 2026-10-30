// Keep compiled-regex JIT and PostgreSQL tests from exhausting the validation
// regexes' 250ms wall-clock timeout when coverage instrumentation is enabled.
[assembly: Xunit.CollectionBehavior(MaxParallelThreads = 2)]
