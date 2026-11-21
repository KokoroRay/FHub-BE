// Bound concurrent collections so instrumented validation regexes remain stable.
[assembly: Xunit.CollectionBehavior(MaxParallelThreads = 2)]
