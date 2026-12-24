# 1. Décision et justification : Système d’Inputs

## 1.1 Besoins techniques identifiés

Avant de trancher, le système d'entrées **doit** :

* **Supporter plusieurs périphériques nativement** (clavier, souris, manettes) sans réécrire la logique métier pour chaque matériel.
* **Rester maintenable et évolutif** sur le package officiel Unity, sans casser les événements ni les contextes de jeu.
* **Permettre le rebinding et un menu dynamique** grâce à des bindings regroupés et sauvegardables.
* **Sécuriser le travail en équipe** (limiter les erreurs de chaînes en dur et les pertes d'état en mémoire).

---

## 1.2 Options explorées (écosystème Unity)

Dans la documentation officielle d'Unity, on distingue l'ancien système et le nouveau package *Input System*, avec plusieurs façons de lire les entrées ([Unity Manual — Input](https://docs.unity3d.com/6000.2/Documentation/Manual/Input.html), [About responding to input](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/about-responding-to-input.html))pour info ya pas de liste donc faudra vérifier a la main.

1. **Ancien système — Legacy Input Manager (`UnityEngine.Input`)**
* *Référence :* [Legacy Input — Unity Manual](https://docs.unity3d.com/6000.2/Documentation/Manual/InputLegacy.html) (déprécié / amené à disparaître).
* *Principe :* interrogation directe dans `Update()` (`Input.GetKeyDown`, `Input.GetMouseButtonDown`).
* *Limites :* couplage fort au matériel, support manette limité, aucun rebinding natif ni composite propre, pièges de nommage (`Alpha0`, `Return`).


2. **Nouveau système — Polling direct des périphériques (`Keyboard.current`, `Mouse.current`)**
* *Référence :* [About responding to input](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/about-responding-to-input.html).
* *Principe :* lecture directe des contrôles matériels dans `Update()` sans passer par des `InputAction`.
* *Limites :* maintenance lourde, reconstruction manuelle des vecteurs (ex. `Z/Q/S/D` + stick), pas de bascule en bloc par `InputActionMap`, menu dynamique/rebinding coûteux à superposer.


3. **Nouveau système — Actions par lookup (`InputActionAsset` / `FindActionMap`) ou `PlayerInput`**
* *Références :* [Input action assets](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.17/manual/ActionAssets.html), [Responding to Actions](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.8/manual/RespondingToActions.html), [Polling actions](https://docs.unity3d.com/Packages/com.unity.inputsystem@6.7/manual/polling-actions.html).
* *Principe :* utilisation d'un `.inputactions` avec recherches par chaîne (`FindActionMap("Nom")`) ou composant `PlayerInput` dans l'Inspector.
* *Limites :* fautes de frappe et renommages détectés seulement à l'exécution ; couplage plus délicat si l'on veut un état global persistant unique.


4. **Nouveau système — Actions + Génération de classe C# (`PlayerControls`) *(Retenue)***
* *Références :* [Generate C# API from actions](https://docs.unity3d.com/Packages/com.unity.inputsystem@7.1/manual/generate-cs-api-from-actions.html), [Input action assets](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.17/manual/ActionAssets.html).
- *Principe :* activation de *Generate C# Class* sur l'asset `.inputactions` pour obtenir un accès typé (`PlayerInputAction`, ex. `GameInput.Actions.walk`), couplé à une façade statique **`GameInput`** (initialisation paresseuse + nettoyage `SubsystemRegistration` pour le *Domain Reload*) et à la persistance JSON (`SaveBindingOverridesAsJson()` / `LoadBindingOverridesFromJson()` via `PlayerPrefs`).
- *Points de vigilance :* activer les maps (`Enable()` / `Disable()`), ignorer les en-têtes de composites lors du rebinding, ne pas appeler `action.bindings` dans `Update()` (allocations GC), et garder à l'esprit que l'état statique actuel vise un joueur unique (un éventuel split-screen local demandera des instances/profils par joueur).


5. **Nouveau système — Création d'actions 100 % en code**
* *Référence :* [Input Action Assets](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.8/manual/ActionAssets.html) (*Creating Actions in code*).
* *Principe :* instancier `InputActionMap` et `InputAction` uniquement par script.
* *Limites :* moins lisible pour les membres non focalisés sur le code, composites et control schemes plus lourds à maintenir.



---

## 1.3 Résumé

Le *polling* (options 1 et 2) oblige à gérer les touches au cas par cas et complique les menus dynamiques ; les lookups textuels (option 3) sont moins sûrs en équipe ; le 100 % code (option 5) réduit le confort visuel. L'approche **Actions + classe C# générée** (option 4) regroupe les bindings, gère les composites (*2D Vector*) et l'isolation par contexte (`Enable()` / `Disable()`), tout en sécurisant les noms à la compilation.

---

## 1.4 Décision retenue

Nous retenons **l'Option 4 (Actions + classe C# générée)** pilotée par la façade statique **`GameInput`** (initialisation paresseuse, nettoyage sur `SubsystemRegistration`) avec sauvegarde/chargement JSON via `PlayerPrefs`. C'est la solution la plus logique et la plus maintenable pour notre groupe, avec une adaptation architecturale prévue uniquement si un mode multi-joueur local / split-screen devient requis.