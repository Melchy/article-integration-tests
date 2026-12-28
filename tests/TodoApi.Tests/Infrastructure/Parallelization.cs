// Tests of all classes run in parallel, also tests of the same class. Each has its own instance of the class, so they do
// not share its fields.
[assembly: Parallelizable(ParallelScope.Children)]
[assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
