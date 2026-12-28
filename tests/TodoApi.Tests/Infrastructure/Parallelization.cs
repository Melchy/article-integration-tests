using TodoApi.Tests.Infrastructure;
using TUnit.Core.Interfaces;

// TUnit runs all tests in parallel by default. The limit is the same as the default of NUnit, the number of cores.
[assembly: ParallelLimiter<OneTestPerCore>]

namespace TodoApi.Tests.Infrastructure;

public sealed class OneTestPerCore : IParallelLimit
{
    public int Limit => Environment.ProcessorCount;
}
