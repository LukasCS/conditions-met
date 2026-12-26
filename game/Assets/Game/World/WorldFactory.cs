// The world package: a real landscape to the horizon. One object for IValleyWorld and IValleyMood.
using System.Runtime.CompilerServices;
using CM.Contracts;

[assembly: InternalsVisibleTo("CM.Tests.Edit.World")]

namespace CM.World
{
    public static class WorldFactory
    {
        public static IValleyWorld Create(Services s) => new ValleyWorld(s);
    }
}
