using System.Collections.Generic;
using Unscrew.Core;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// Finds which parts cover which screw with one ray per screw along its removal direction.
    /// Parts never move before they fall, so one pass at level start is enough; LevelState then only counts
    /// down when a covering part falls.
    /// </summary>
    public static class BlockingService
    {
        /// <summary>Start slightly inside the screwed part, so a cover lying flat on the surface is still hit.</summary>
        const float StartDepth = 0.02f;
        const float MaxDistance = 200f;
        static readonly RaycastHit[] Hits = new RaycastHit[128];

        public static int[][] Compute(LevelData data, ModelInstance model)
        {
            Physics.SyncTransforms();
            PhysicsScene physics = model.Root.gameObject.scene.GetPhysicsScene();
            var result = new int[data.screws.Length][];
            var found = new List<int>();
            for (int s = 0; s < result.Length; s++)
            {
                found.Clear();
                Vector3 dir = model.Root.TransformDirection(ModelBuilder.ToVector(data.screws[s].dir, Vector3.up)).normalized;
                Vector3 pos = model.Root.TransformPoint(ModelBuilder.ToVector(data.screws[s].pos, Vector3.zero));
                int n = physics.Raycast(pos - dir * StartDepth, dir, Hits, MaxDistance, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    if (Hits[i].collider.TryGetComponent(out PartView part) && part.transform.IsChildOf(model.Root)) found.Add(part.Index);
                    else if (model.Anchor != null && Hits[i].collider.transform.IsChildOf(model.Anchor.transform)) found.Add(LevelDef.AnchorBlocker);
                }
                result[s] = found.ToArray();
            }
            return result;
        }
    }
}
