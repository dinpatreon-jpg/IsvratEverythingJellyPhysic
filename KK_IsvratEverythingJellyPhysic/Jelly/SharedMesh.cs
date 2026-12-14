using HS2Studio.SoftBody;
using UnityEngine;

namespace IsvratJelly
{
    /// <summary>
    /// For a plugin that reshapes a body or garment mesh which this plugin
    /// also draws (FootShape sculpts the feet into its own copy of the
    /// body). Where the soft flesh runs, the renderer draws this plugin's
    /// working copy, made from a source mesh; another mesh put on the
    /// renderer has the soft parts built anew. So a plugin like that reads
    /// the shape shown from SourceOf and hands its own mesh over with Use
    /// instead of putting it on the renderer. Called by reflection: the type
    /// is IsvratJelly.SharedMesh in the assembly IsvratEverythingJellyPhysic.
    /// Main thread only.
    /// </summary>
    public static class SharedMesh
    {
        /// <summary>The mesh this plugin's working copy on the renderer is
        /// made from, while the renderer draws that copy; null when it draws
        /// something else (the plugin is off for the character, or not
        /// built yet) - then the renderer's own mesh is the one shown.</summary>
        public static Mesh SourceOf(SkinnedMeshRenderer renderer)
        {
            return SbSoft.SourceOf(renderer);
        }

        /// <summary>The renderer is to show this mesh: the same body or
        /// garment (vertex count, triangles, bone weights) with other
        /// positions, normals or UVs. Called again with the same mesh after
        /// writing it. True when this plugin took it and draws it under the
        /// physics; false when the caller has to put the mesh on the renderer
        /// itself (this plugin does not draw there, or it is another
        /// body).</summary>
        public static bool Use(SkinnedMeshRenderer renderer, Mesh mesh)
        {
            return SbSoft.UseSource(renderer, mesh);
        }
    }
}
