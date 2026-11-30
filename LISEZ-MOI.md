# Babel : boucle de jeu pour Unity

L'étage 1 jouable avec des formes provisoires, construit d'après les pièces déclarées (onglet Rooms, F1-01 à F1-06).
Tous les paramètres sont expliqués dans le document « Babel : paramètres des scripts Unity », et en survolant chaque champ dans l'Inspector.

## Démarrage

**Avec le projet fourni** (dossier `BabelUnity`) :
1. Unity Hub > **Add** > **Add project from disk**, choisis le dossier `BabelUnity`, puis ouvre-le avec Unity 6 (ou 2022.3).
2. À la première ouverture, Unity propose de **créer les prefabs gris et la scène** : clique sur **Créer**.
3. La scène `Assets/Babel/Scenes/Floor1_Greybox` s'ouvre. Appuie sur Play et clique dans la vue Game.

**Dans un projet existant** : copie ce dossier `Babel` dans `Assets`, puis menu **Babel > Créer les prefabs gris et la scène**.

## Les prefabs gris

Chaque meuble et chaque personnage est un prefab gris à la bonne taille, dans `Assets/Babel/Prefabs/Greybox` (18 prefabs). La scène est construite avec ces prefabs : quand tu remplaces le contenu d'un prefab par ton modèle, tous les exemplaires de la scène changent.

Pour remplacer un prefab par ton modèle :
1. Double-clique sur le prefab pour l'ouvrir.
2. Glisse ton modèle dedans, en enfant de la racine. Le pivot est au sol, au centre, et l'avant regarde vers +Z (la flèche bleue).
3. Supprime les blocs gris (Desk, Counter, Body...) mais **garde les objets spéciaux** : Seat, Approach, Pile, Hands, Light, et les composants (Desk, Shelf Bay, Bed...). Vérifie qu'il reste un collider.
4. Sauvegarde le prefab : toute la scène est à jour.

La liste complète des modèles à faire, avec tailles et priorités, est dans l'onglet **Modèles 3D** de la feuille de backlog.

**Babel > Reconstruire la scène avec les prefabs** recrée la scène sans toucher à tes prefabs.

## Touches

ZQSD / WASD ou flèches pour marcher, Maj pour courir, souris pour regarder, E pour utiliser, Échap pour le menu pause.

**Écrire** : à ton bureau, E pour t'asseoir. La caméra se penche sur la feuille et chaque touche du clavier écrit une lettre dans le livre (Échap mis à part). Une touche qui n'a pas de lettre, comme Entrée, Retour arrière ou un chiffre, écrit un signe au hasard : à Babel on n'efface rien. Chaque livre a une longueur tirée au hasard, entre 120 et 360 lettres (Game Config > Min / Max Book Letters). Échap pour te lever, puis E pour prendre les livres finis.

**Bonus d'étagère** : quand une bibliothèque reçoit son dernier livre, tu gagnes en plus la moitié de ce que ses livres ont rapporté (Game Config > Full Shelf Bonus).

**Déplacements du personnel** : au lancement, le Game Manager construit la zone où l'on peut marcher à partir des colliders de la scène (composant Runtime NavMesh). Écrivains et bibliothécaires contournent ainsi les box, les bureaux et les murs. Un meuble sans collider est traversé : garde un collider sur tes modèles.

## Les salles

Plus d'étages : des salles reliées par des couloirs et des passages, à des hauteurs différentes.

| Salle | Où | Taille | Livres | Comment on y entre |
|---|---|---|---|---|
| La salle principale | au sol | l'ancien étage 1 | 640 | dès le début |
| La bibliothèque municipale | au nord, après un couloir de 15 m | 32 × 24 m, 7 m de haut | 1 152 | la porte nord, ouverte par le narrateur quand la salle principale est pleine |
| La bibliothèque des Belmont | 10 m sous terre, après un escalier de pierre | 72 × 72 m, 20 m de haut | 4 608 | la porte du fond de la bibliothèque municipale, quand elle est pleine |
| Les backrooms | au-dessus de tout | un labyrinthe de 120 × 120 m, puis, au bout d'un couloir, l'atrium (inspiré du Level 188) : 100 × 60 m, 10 étages de galeries découpées en petites pièces pleines de bibliothèques, autour d'un vide de 76 × 36 m qui plonge dans le noir, sans garde-corps ; une cage d'escalier monte d'étage en étage | 58 208 | la trappe au plafond de la salle principale, avec l'échelle portable gagnée en remplissant la bibliothèque des Belmont |

- **Le narrateur** parle au milieu de l'écran quand une salle est pleine ou qu'une porte s'ouvre. Ses phrases se règlent sur les composants **Room** (Narrator On Complete) et **Passage** (Narrator On Open), avec une voix facultative (Narrator Clip).
- **Room** : une salle. Toutes les Shelf Bay placées dessous lui appartiennent. Sa zone (cadre orange) sert à savoir où est le joueur. Les salles loin du joueur sont cachées, pour garder de bons FPS.
- **Chaque salle n'est chargée qu'une fois ouverte** : sa scène (`Scenes/Rooms/Room_municipal`, `Room_belmont`, `Room_backrooms`, créées et ajoutées au build par le menu Babel), ou, sans scène, construite par le code. Tant qu'une salle est fermée, elle ne coûte rien. Ouvre une scène de salle pour la retravailler à la main ; **Babel > Recréer les scènes des salles** les refait.
- **Les milliers de bibliothèques** partagent le même maillage de cadre et utilisent l'instanciation GPU : la carte graphique les dessine en quelques appels. Recrée les prefabs gris (Babel > Créer les prefabs gris et la scène) pour en profiter.
- **Tomber dans le vide** de l'atrium des backrooms te ramène à sa porte, et le narrateur commente (Room : Fall Limit Y, Fall Respawn, Narrator On Fall).
- **Passage** : une porte (s'ouvre quand une salle est pleine), une trappe (il faut un objet, l'échelle), ou un retour (toujours ouvert). Son point **Climb To** est l'endroit où l'on arrive.
- **Le personnel** reste dans son groupe de salles (**Zone**) : il ne monte pas à l'échelle. Les backrooms ont leurs propres bureaux d'écrivains, et les bibliothécaires embauchés y vont quand c'est là qu'on en a le plus besoin.
- Les salles sont des formes provisoires dans `Scripts/Bootstrap/LibraryRooms.cs`, à redessiner d'après tes plans. Leurs murs et leurs décors sont fusionnés en quelques gros objets ; seules les bibliothèques restent séparées.

## Les styles (meubles détaillés et papiers peints)

Deux habillages de l'étage, en plus des prefabs gris :
- **Babel classique** : bibliothèques en noyer avec moulures et livres reliés cuir à filets dorés, bureaux à pieds tournés avec sous-main en cuir vert, machine à écrire ancienne, lampe à huile en laiton, papier peint ocre à motif hexagonal, parquet sombre.
- **Bureau (Stanley Parable)** : étagères en acier beige remplies de classeurs identiques bien alignés, bureaux en stratifié beige avec écran cathodique, chaises de bureau, cloisons en tissu bleu-gris, moquette en dalles, plafond en dalles acoustiques et néons à lumière froide.

Menu **Babel > Styles**, puis le style voulu. Ça crée les prefabs du style (`Assets/Babel/Prefabs/Style_Babel` ou `Style_Bureau`) et une scène à part (`Scenes/Floor1_Babel` ou `Floor1_Bureau`). La scène grise et ses prefabs ne bougent pas. Les meubles gardent les mêmes tailles et les mêmes points (Seat, Approach, Pile) : tu peux toujours remplacer leur contenu par tes modèles.

Les textures sont dans `Assets/Babel/Art/Textures` et se répètent sans raccord. Le shader **Babel/World Tiled** les pose à l'échelle du monde : un mur étiré ne déforme pas le motif. Dans le matériau, **Tile Size** règle la taille d'un motif en mètres.

## Le menu Babel

- **Créer les prefabs gris et la scène** : les 18 prefabs et la scène de l'étage 1.
- **Reconstruire la scène avec les prefabs** : refait la scène, garde tes prefabs.
- **Construire l'étage 1 dans la scène** : l'étage en blocs dans la scène ouverte, sans prefabs.
- **Créer un Game Config** : le fichier qui contient tous les chiffres, relié tout seul au Game Manager.
- **Effacer la sauvegarde** / **Ouvrir le dossier de sauvegarde**.
- **Renuméroter bureaux et étagères** : après avoir ajouté ou supprimé des meubles.

## Pratique dans l'Inspector

- Chaque champ a une explication au survol.
- Clic droit sur le titre d'un composant pour ses actions (créer les points, générer un meuble, tests).
- Ajouter **Desk** ou **Shelf Bay** à un objet crée tout seul les points dont il a besoin.
- Repères colorés dans la scène : vert = siège, jaune = point du bibliothécaire, bleu = pile de livres, cyan = personnel, rouge = contour du pilier, orange = zones.
- En jeu, l'Inspector du Game Manager montre les chiffres en direct et des boutons de test (+1000 pièces, remplir les étagères...).
- Les améliorations se modifient dans le Game Config (nom, prix, gain, niveau maximum).

## Les dossiers

| Dossier | Contenu |
|---|---|
| `Scripts/Core` | Game Manager, Game Config, sauvegarde, améliorations |
| `Scripts/World` | Bureaux, bibliothèques, salles, passages (portes, trappe), stations, lit, renard, zone musicale, formes provisoires |
| `Scripts/Agents` | Écrivains, bibliothécaires, marche |
| `Scripts/Player` | Déplacement, interaction, touches |
| `Scripts/UI` | Interface provisoire (Debug Hud) |
| `Scripts/Bootstrap` | Construction de l'étage 1 |
| `Editor` | Menu Babel, création des prefabs gris, Inspector du Game Manager |
| `Prefabs/Greybox` | Les prefabs gris (créés à la première ouverture) |
| `Scenes` | La scène Floor1_Greybox (créée à la première ouverture) |
| `Generated` | Matériaux créés par « Construire l'étage 1 » (apparaît à la première construction) |
