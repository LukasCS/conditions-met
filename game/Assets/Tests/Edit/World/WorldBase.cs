using System;
using CM.Contracts;
using CM.Core;
using CM.World;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.WorldTests
{
    /// Builds the valley once for all tests of a class.
    public abstract class WorldBase
    {
        internal Services services; internal FakeRig rig; internal ValleyWorld world; internal ISim sim;

        [OneTimeSetUp]
        public void BuildValley()
        {
            services = Fakes.Make();
            rig = (FakeRig)services.Rig;
            // The real models when CM.Art is there. The test assembly has no reference to it on purpose: World may not need it.
            var factory = Type.GetType("CM.Art.ArtFactory, CM.Art");
            if (UseRealArt && factory != null) services.Art = (IArt)factory.GetMethod("Create").Invoke(null, null);
            world = (ValleyWorld)WorldFactory.Create(services);
            services.World = world;
            sim = SimFactory.Create(new MatchSetup());
            world.Show(sim.Setup.ValleyId, sim.Map);
            world.SetNodes(sim.Nodes);
            Debug.Log($"CM WORLD built in {world.BuildSeconds:0.00} s");
        }

        [OneTimeTearDown]
        public void Clear()
        {
            world.Hide();
            UnityEngine.Object.DestroyImmediate(world.Root);
            UnityEngine.Object.DestroyImmediate(rig.Root.gameObject);
        }

        protected virtual bool UseRealArt => true;
        internal void Run(float seconds, float step = 0.05f) { for (float t = 0; t < seconds; t += step) world.Tick(step); }
    }
}
