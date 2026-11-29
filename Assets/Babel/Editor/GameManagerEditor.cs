using UnityEditor;
using UnityEngine;

namespace Babel.EditorTools
{
    /// <summary>Adds live numbers and test buttons under the Game Manager's settings.</summary>
    [CustomEditor(typeof(GameManager))]
    public class GameManagerEditor : Editor
    {
        public override bool RequiresConstantRepaint() { return Application.isPlaying; }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var gm = (GameManager)target;
            EditorGUILayout.Space();

            if (!Application.isPlaying || gm.State == null)
            {
                EditorGUILayout.HelpBox("En jeu, les chiffres en direct et des boutons de test apparaissent ici.", MessageType.Info);
                if (GUILayout.Button("Renuméroter bureaux et étagères")) gm.RenumberWorld();
                return;
            }

            EditorGUILayout.LabelField("En direct", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Pièces", DebugHud.Fmt(gm.State.coins));
            EditorGUILayout.LabelField("Valeur d'un livre", DebugHud.Fmt(gm.BookValue));
            EditorGUILayout.LabelField("Livres rangés", gm.BooksOnShelves + " / " + gm.ShelfCapacity);
            EditorGUILayout.LabelField("Écrivains", gm.Writers.Count + " / " + gm.WriterDeskCount + " bureaux, " + DebugHud.Fmt(gm.PagesPerSecond) + " pages/s, " + gm.BlockedWriters + " bloqués");
            EditorGUILayout.LabelField("Bibliothécaires", gm.Bookkeepers.Count + ", portent " + gm.BookkeeperCarry + " livre(s), " + gm.BookkeeperSpeed.ToString("0.0") + " m/s");
            EditorGUILayout.LabelField("Écriture à la main", DebugHud.Fmt(gm.HandPagesPerSecond) + " pages/s");
            EditorGUILayout.LabelField("Livres écrits / rangés", gm.State.booksWritten + " / " + gm.State.booksShelved);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tests", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+100 pièces")) gm.AddCoins(100);
            if (GUILayout.Button("+1000 pièces")) gm.AddCoins(1000);
            if (GUILayout.Button("+100 000 pièces")) gm.AddCoins(100000);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Remplir les étagères")) gm.FillAllShelves();
            if (GUILayout.Button("Sauvegarder")) gm.Save();
            if (GUILayout.Button("Tout effacer") && EditorUtility.DisplayDialog("Babel", "Effacer la sauvegarde et repartir de zéro ?", "Effacer", "Annuler")) gm.EraseSaveAndRestart();
            EditorGUILayout.EndHorizontal();
        }
    }
}
