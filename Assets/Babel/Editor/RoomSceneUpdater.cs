using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Babel.EditorTools
{
    /// <summary>
    /// Keeps the room scenes (Assets/Babel/Scenes/Rooms) up to date by themselves. Every time the scripts recompile
    /// (after a git pull, say), it:
    ///   - creates the room scenes that are missing;
    ///   - rebuilds, in each room, only the group "Généré automatiquement" when the code made a new version of it;
    ///   - updates the Room's settings the code owns, except those you changed by hand.
    /// Everything else in the scene is yours and is never touched. A scene with unsaved changes is skipped (save it, it'll be done next time).
    /// </summary>
    [InitializeOnLoad]
    public static class RoomSceneUpdater
    {
        static RoomSceneUpdater()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!AssetDatabase.IsValidFolder(GreyboxGenerator.PrefabFolder)) return; // the project isn't set up yet
                UpdateAll(false, false);
            };
        }

        [MenuItem("Babel/Mettre à jour les scènes des salles", false, 3)]
        static void UpdateMenu() { UpdateAll(false, true); }

        public static void UpdateAll(bool overwrite, bool verbose)
        {
            EnsureFolder(GreyboxGenerator.RoomSceneFolder);
            var previousActive = SceneManager.GetActiveScene();
            int created = 0, updated = 0;
            foreach (var id in Floor1Builder.RoomIds)
            {
                string path = GreyboxGenerator.RoomSceneFolder + "/Room_" + id + ".unity";
                var scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (wasOpen && scene.isDirty)
                {
                    Debug.LogWarning("Babel : la scène " + path + " a des modifications non enregistrées, elle n'a pas été mise à jour. Enregistre-la, puis Babel > Mettre à jour les scènes des salles.");
                    continue;
                }
                bool exists = File.Exists(path);
                if (exists && overwrite && wasOpen) { EditorSceneManager.CloseScene(scene, true); wasOpen = false; }
                if (!exists || overwrite)
                {
                    scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    SceneManager.SetActiveScene(scene);
                    WithFactories(() => Floor1Builder.BuildRoom(id, GreyboxGenerator.InstantiatePiece));
                    EditorSceneManager.SaveScene(scene, path);
                    EditorSceneManager.CloseScene(scene, true);
                    created++;
                }
                else
                {
                    if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    SceneManager.SetActiveScene(scene);
                    if (UpdateScene(scene, id)) { EditorSceneManager.SaveScene(scene); updated++; }
                    if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
                }
                GreyboxGenerator.AddToBuild(path);
            }
            if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
            AssetDatabase.SaveAssets();
            if (created + updated > 0 || verbose)
                Debug.Log("Babel : scènes des salles à jour (" + created + " créée(s), " + updated + " mise(s) à jour) dans " + GreyboxGenerator.RoomSceneFolder + ".");
        }

        /// <summary>Brings one room scene up to date. Returns true if it changed.</summary>
        static bool UpdateScene(Scene scene, string id)
        {
            Room room = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<Room>(true))
                    if (r.roomId == id) room = r;
            if (room == null)
            {
                Debug.LogWarning("Babel : pas de composant Room « " + id + " » dans sa scène ; rien n'a été mis à jour.");
                return false;
            }
            bool changed = false;
            var marker = room.GetComponentInChildren<GeneratedRoomPart>(true);
            if (marker == null)
            {
                // A room scene made before the generated group existed: gather what the code had made into the group.
                var group = new GameObject(GeneratedRoomPart.GroupName);
                group.transform.SetParent(room.transform, false);
                marker = group.AddComponent<GeneratedRoomPart>();
                marker.Remember(room);
                if (id == "backrooms")
                {
                    for (int i = room.transform.childCount - 1; i >= 0; i--)
                    {
                        var child = room.transform.GetChild(i);
                        if (child != group.transform) child.SetParent(group.transform, true);
                    }
                    marker.version = "1";
                }
                else if (id == "belmont")
                {
                    var walls = room.transform.Find("Murs (12 m)");
                    if (walls != null) { walls.SetParent(group.transform, true); marker.version = "2"; }
                }
                changed = true;
            }
            string want = Floor1Builder.GeneratedVersion(id);
            if (marker.version != want)
            {
                for (int i = marker.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(marker.transform.GetChild(i).gameObject);
                WithFactories(() => { Floor1Builder.BuildGeneratedContent(id, marker.transform, room, GreyboxGenerator.InstantiatePiece); return (GameObject)null; });
                marker.version = want;
                changed = true;
            }
            if (Floor1Builder.ApplySpec(room, marker)) changed = true;
            if (changed) { EditorUtility.SetDirty(room); EditorUtility.SetDirty(marker); }
            return changed;
        }

        static void WithFactories(System.Func<GameObject> build)
        {
            Visuals.Greyscale = true;
            Visuals.ClearCache();
            Visuals.MaterialFactory = GreyboxGenerator.SaveMaterial;
            try { build(); }
            finally
            {
                Visuals.MaterialFactory = null;
                Visuals.Greyscale = false;
                Visuals.ClearCache();
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
