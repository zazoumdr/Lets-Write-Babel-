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
| La bibliothèque municipale | derrière la porte nord | **vide : à construire** (sol et lampe provisoires) | selon tes bibliothèques | la porte nord, ouverte par le narrateur quand la salle principale est pleine |
| La bibliothèque des Belmont | après la municipale | **à construire** : 72 × 108 m, murs de 12 m avec l'entrée au sud (z = 50), sol et lampe provisoires | selon tes bibliothèques | la porte de la bibliothèque municipale, quand elle est pleine |
| Les backrooms | au-dessus de tout | le labyrinthe de 120 × 120 m, 3 m de haut (le reste est à construire) | 7 680 | la trappe au plafond de la salle principale, avec l'échelle portable gagnée en remplissant la bibliothèque des Belmont |

- **Le narrateur** parle au milieu de l'écran quand une salle est pleine ou qu'une porte s'ouvre. Ses phrases se règlent sur les composants **Room** (Narrator On Complete) et **Passage** (Narrator On Open), avec une voix facultative (Narrator Clip).
- **Room** : une salle. Toutes les Shelf Bay placées dessous lui appartiennent. Sa zone (cadre orange) sert à savoir où est le joueur. Les salles loin du joueur sont cachées, pour garder de bons FPS.
- **Chaque salle n'est chargée qu'une fois ouverte** : sa scène (`Scenes/Rooms/Room_municipal`, `Room_belmont`, `Room_backrooms`, créées et ajoutées au build par le menu Babel), ou, sans scène, construite par le code. Tant qu'une salle est fermée, elle ne coûte rien. Ouvre une scène de salle pour la retravailler à la main ; **Babel > Recréer les scènes des salles** les refait.
- **Les milliers de bibliothèques** partagent le même maillage de cadre et utilisent l'instanciation GPU : la carte graphique les dessine en quelques appels. Recrée les prefabs gris (Babel > Créer les prefabs gris et la scène) pour en profiter.
- **Un trou dans une salle** : sur le composant Room, Fall Limit Y (la hauteur sous laquelle on est tombé), Fall Respawn (où l'on se réveille) et Narrator On Fall (la phrase du narrateur).
- **Passage** : une porte (s'ouvre quand une salle est pleine), une trappe (il faut un objet, l'échelle), ou un retour (toujours ouvert). Son point **Climb To** est l'endroit où l'on arrive.
- **Le personnel** reste dans son groupe de salles (**Zone**) : il ne monte pas à l'échelle. Les backrooms ont leurs propres bureaux d'écrivains, et les bibliothécaires embauchés y vont quand c'est là qu'on en a le plus besoin.
- Les salles sont des formes provisoires dans `Scripts/Bootstrap/LibraryRooms.cs`, à redessiner d'après tes plans. Leurs murs et leurs décors sont fusionnés en quelques gros objets ; seules les bibliothèques restent séparées.

## Construire une salle à la main

1. **Ouvre la scène de la salle** : `Assets/Babel/Scenes/Rooms/Room_municipal.unity` (ou `Room_belmont`, `Room_backrooms`). Elle contient un objet `Room_municipal` et, dessous, l'objet qui porte le composant **Room**.
2. **Mets tout ce que tu construis sous l'objet Room** : sols, murs, bibliothèques, bureaux, lampes. Ce qui est ailleurs n'appartient à aucune salle.
3. **Les bibliothèques** : le prefab `Prefabs/Greybox/Bookcase`, ou ton propre modèle s'il garde un composant Shelf Bay, un point Approach (où se place le bibliothécaire, environ 1 m devant) et un collider. **Les bureaux d'écrivains** : le prefab `Desk_Writer`.
4. **Après avoir ajouté, dupliqué ou supprimé des meubles** : clic droit sur le composant Room > **Renuméroter les bibliothèques et bureaux de cette salle**, puis enregistre la scène. Chaque meuble a ainsi son numéro de sauvegarde. Si tu oublies, le jeu le fait au lancement et te prévient dans la Console.
5. **Le cadre orange de la Room** (Area Center, Area Size) doit couvrir toute la salle et son couloir. Il sert à savoir où est le joueur, à cacher les salles lointaines et à calculer où le personnel peut marcher.
6. **Des colliders partout** (sols, murs, meubles) : sans collider, le joueur et le personnel passent au travers.
7. **La porte vers la salle suivante** est déjà dans la scène de la municipale (« Porte vers la bibliothèque des Belmont ») : déplace-la où tu veux. Le narrateur l'ouvre quand toutes les bibliothèques de la salle sont pleines. **Une salle sans bibliothèque ne se termine jamais.**
8. **Toutes les salles partagent le même monde.** La porte nord de la salle principale est en (0, 0, 10,5) : construis la municipale derrière, vers +Z, et la salle des Belmont où tu veux après. La trappe des backrooms est au plafond de la salle principale, en (-8,5, 6, -1,5) ; on arrive dans les backrooms en (-8,5, 8,25, -0,3).
9. **Pas de Game Manager, de joueur, de caméra ni de lumière directionnelle** dans une scène de salle : ils viennent de la scène principale.
10. **Le sol et la lampe provisoires** (groupe « Temporaire ») sont là pour pouvoir entrer dans une salle vide : supprime-les quand tu as les tiens.
11. **Les scènes des salles se mettent à jour toutes seules.** Dans chaque salle, le groupe **« Généré automatiquement (ne rien mettre dedans) »** contient ce que fait le code : les murs de 12 m des Belmont, le labyrinthe des backrooms.
    - À chaque recompilation des scripts (après un `git pull`, par exemple), Unity reconstruit ce groupe si le code a changé, crée les scènes de salles qui manquent et met à jour les réglages de la Room.
    - **Tout le reste est à toi et n'est jamais touché** : construis à côté du groupe, sous la Room, pas dedans.
    - Un réglage de la Room que tu as changé à la main (le cadre orange, par exemple) est gardé.
    - Une scène ouverte avec des modifications non enregistrées est sautée : enregistre-la, puis **Babel > Mettre à jour les scènes des salles**.
    - Le sol provisoire et la porte vers la salle suivante sont créés une seule fois, avec la scène : déplace-les ou supprime-les librement.
    - **Babel > Recréer toutes les scènes des salles** efface ton travail, après confirmation.
12. **Le personnel** : les écrivains prennent les bureaux libres des salles ouvertes. Les bibliothécaires restent dans leur groupe de salles (Zone sur la Room) : ceux du rez-de-chaussée ne montent pas dans les backrooms (Zone 1), qui ont leurs bureaux à eux près de la trappe.
13. **La récompense** : la Room des Belmont donne l'échelle (Reward Item = ladder). Les phrases du narrateur se changent sur les composants Room et Passage.
14. **Pour garder de bons FPS** :
    - coche **Static** sur les gros décors fixes ;
    - active **Enable GPU Instancing** sur tes matériaux ;
    - utilise le même prefab pour les meubles répétés ;
    - mets peu de vraies lumières : préfère des objets qui brillent, ou la lumière calculée à l'avance.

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
