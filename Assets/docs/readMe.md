# Documentation du projet

## 1. Objectif et choix de structure
Cette documentation vise à ce que chaque membre de l’équipe comprenne le projet, retrouve facilement les décisions structurantes (pourquoi ce choix et pas un autre), sache utiliser les systèmes et puisse les maintenir ou les faire évoluer.

> **Note de périmètre** : cette documentation a pour but d’expliquer les **systèmes techniques** qui composent le jeu. Elle ne sert pas à justifier des décisions de gameplay d’un point de vue expérience utilisateur (UX) ou artistique : ces choix doivent être tranchés en amont (GDD, maquettes, direction artistique). Ici, chaque système est documenté en suivant quatre étapes simples : *ce qu’on a choisi et pourquoi*, *comment s’en servir*, *comment c’est construit dedans pour pouvoir le maintenir*, et *une vue d’ensemble qui relie les systèmes entre eux*.

Elle suit donc quatre niveaux :
> 1. **Décision et justification** : le choix retenu, les alternatives écartées et les raisons de l’arbitrage.
> 2. **Tutoriels d’utilisation** : comment consommer le système au quotidien (points d’entrée, exemples, dépendances).
> 3. **Implémentation technique et maintenance** : architecture interne, invariants, contraintes, refactoring et mise à jour des tutoriels lors de l’ajout de fonctionnalités.
> 4. **Synthèse transversale** : vue d’ensemble regroupant les décisions de tous les systèmes (et, si besoin, le suivi des fonctionnalités).

*Repère de lecture* : l’ordre `1 → 2 → 3 → 4` reflète la logique de conception. Un membre qui veut juste intégrer une feature peut aller directement en **2** ; la **3** sert de socle pour la maintenance et l’évolution.

*Repère de creation de doc* : l’ordre recomendé est `décision → implémentaiton → tutoriel -> implementation + changement du au turoriel → 4` .le conseil pour garder un workflow propre c'est de suivre c'est ordre car il impose des pauses dans le dev ce qui permet de plus facilement prendre du recule sur ce qui est fait et de se rappeler du context du besion

### Références de la méthode
Pour garantir une base fiable et partagée par toute l’équipe, cette organisation s’appuie sur des standards reconnus du génie logiciel et du jeu vidéo :
- **Architecture Decision Records (ADR)** — Michael Nygard (`adr.github.io`) : format court et standardisé pour tracer les arbitrages techniques et les alternatives écartées.
- **Diátaxis** — Daniele Procida (`diataxis.fr`) : principe de séparation entre les guides pratiques (comment utiliser) et la référence/explication technique (comment ça fonctionne).
- **Technical Design Document (TDD) modulaire** — pratique courante en production de jeu vidéo (conférences GDC) : découper la documentation par sous-système plutôt que de maintenir un document monolithique rapidement obsolète.

## 2. Exemple d’usage de la doc : persona développeur sur le système d’inputs
**Persona** : Léa, développeuse gameplay, doit brancher une action « interagir » à la manette.

- **1. Décision** : vérifier pourquoi le projet utilise l’Input System unifié plutôt qu’un polling dans `Update()`.
- **2. Tutoriel** : suivre l’exemple d’abonnement et vérifier le package requis. utiliser template ia pour parti 1. et utilisé template ia pour partie 2 
- **3. Implémentation & maintenance** : en cas de double déclenchement, inspecter les cartes d’actions, le nettoyage des événements et les invariants de cycle de vie.
- **4. Synthèse** : croiser la décision d’inputs avec les autres systèmes (ex. pause/UI) pour éviter les conflits.


## 2.1 Création des documents / lié a la cration d'une feature (prises de décision)

Personne ne connaît tout d’avance et vous n’avez pas le temps d’écumer tout Internet pour trouver les bonnes références. Voici une méthode lisible pour rédiger vos documents système (à la main ou avec une IA), **organisée dans l’ordre d’écriture** (`1 → 3 → 2 → 4`) tout en gardant l’ordre de lecture (`1 → 2 → 3 → 4`) en repère.

Les étapes à l’intérieur d’une boucle sont notées **`Étape X.Y`** (`X` = étape principale, `Y` = sous-étape de la boucle).

---

### Partie 1 — Décision et justification (à écrire en premier)

 **Informations nécessaires :** uniquement le besoin brut du système et, si pertinent, l’existant déjà en place (pas besoin de tout l’historique) seulement du résumé de synthése en partie 4.

* **Étape 1 : Définir le besoin à partir de l’existant.** Lister ce que le système *doit* faire (ex. inputs : supporter plusieurs manettes sans mapping manuel, rester maintenable, ne pas casser les événements existants). Cela suppose d’avoir déjà fait quelques passes de la boucle ci-dessous.
* **Étape 2.1 : Comprendre l’option** (fonctionnement concret).
* **Étape 2.2 : Lister avantages / inconvénients** (incluant limites techniques, GC, couplage).
* **Étape 2.3 : Évaluer face aux besoins** (répéter la boucle `2.1 → 2.3` sur 2–3 options, puis trancher).
* **Étape 3 : Garde-fou d’architecture.** utilisé le résumé des systéme lié dans la partie 4 pour garentire que le nouveaux systeme esr cohérent avec les autres .
* **Étape 4 : Cadrage léger.** Valider la décision et une esquisse d’implémentation avant de coder.

**note :** L'architecture tranche les qualités durables et les frontières (coût, évolutivité, couplage)  
l'implémentation réalise concrètement les fonctionnalités dans ce cadre, avec un choix de solutions souvent plus restreint.Il n'y a pas de régle formel la distinction est au final subjective. 

### Partie 3 — Implémentation technique et maintenance (à écrire en deuxième)

* **Informations nécessaires (économie de contexte / tokens si IA, et cadrage direct si à la main) :**
1. **Le document / contexte de l’étape précédente** (la décision de la Partie 1, pas toute la conversation).
2. **Les Parties 4 des autres systèmes**(pour respecter les frontières et dépendances).


* **Sources recommandées (design logiciel & architecture jeu) :**
* *Game Programming Patterns* (Robert Nystrom) — *Command*, *Component*, *Observer*, *Event Queue*, *Singleton* (et ses limites).
* *Refactoring.Guru* — patrons classiques et *code smells* pour cadrer le découplage et le refactoring.
* *Documentation Unity* — organisation des dossiers, cycle de vie et `ScriptableObject` / assets partagés.


* **Boucle d’implémentation :**
* **Étape 3.1 : Coder léger** (structure de dossiers, classes minimales, invariants : ex. `Enable()`/`Disable()`, pas de `bindings` dans `Update()`, instance unique vivante).
* **Étape 3.2 : Tester à l’usage** (vérifier rebinding, persistance, trous logiques).
* **Étape 3.3 : Ajuster et mettre à jour la doc** (refacto ciblé, mise à jour des contraintes et de la Partie 2 si l’API change).



### Partie 2 — Tutoriels d’utilisation (à écrire en troisième)

* **Informations nécessaires :** normalement les cas d'utilisation devrait découlé des besion formuler en partie 1 et le document 3 de l'implementatio devrait avoire toutes les informations nécéssaire pour faire les tutoriels qui peuvent aussi d'aillieurs servire de test de non-regression.

### Partie 4 — Synthèse transversale (à écrire en dernier, puis mettre à jour)

* **Informations nécessaires :** le code final (ou un extrait/résumé) et les Parties 4 existantes.
* **Ce qu’il faut produire :**
1. **un mini réusmé de la partie 1 (choix architecureaux + justificaiton)** du system actuel .
1. **La liste des classes utilisées par le système** (relevée à la main ou en *vibe-coding* / extraction rapide).
2. **Les liens entrants/sortants** avec les autres systèmes .


* **Boucle de mise à jour (à chaque nouvelle feature/système) :**
* **Étape 4.1 : Inventorier les classes** ajoutées/modifiées du système.
* **Étape 4.2 : Croiser avec les autres Parties 4** pour repérer les dépendances ou collisions avant d’étendre le code.


### Notes sur l’usage de l’IA
- **Rester exigeant** : une IA n’est pas un outil magique. Il faut la guider avec précision et garder un esprit critique — mais bien utilisée, elle permet à une équipe non experte d’atteindre un bien meilleur niveau technique.
- **Exiger des sources** : demandez systématiquement des sources fiables (documentation officielle, standards reconnus), vérifiez à quelle catégorie elles appartiennent, et **citez-les dans le document final**.
- **Ce qu’elle fait le mieux** : l’IA brille pour orienter rapidement vers des sources solides (y compris des concepts déjà connus auxquels on n’aurait pas pensé) et pour résumer des blocs courts (par exemple expliquer ce que fait une fonction précise à partir de la doc).

### tests

- **tutoriel / test** : normelement les test devrait eetre la version plus exhaustive des tutoriels donc il faudra faire la meme chose c'est a dire des besion définire tout les cas d'utilisation pertinant et grace au information de l'impémentation faire les test et possiblement rajouter dans la partie tutoriel des informations concernant la creation de test du system 

### 2.2 Détails d’utilisation et de maintenance de la documentation
- **Guide de démarrage (Onboarding / Setup)** : version exacte du moteur, clonage, scène de départ et lancement d’un build de test.
- **`CONTRIBUTING.md` (conventions Git, branches et commits)** : ce fichier conserve le nom standard attendu en génie logiciel à la racine du dépôt plutôt que d’être rangé comme un système à part entière. Il suit la même logique en 4 points (1. choix du workflow, 2. tutoriel commit/PR, 3. *sans objet* si aucun outillage interne, 4. synthèse).
- **`convention.md` (source unique de vérité)** : répertorie toutes les conventions utilisées dans le logiciel. Lorsqu’un système introduit une convention de nommage qui lui est propre (ex. format des actions d’inputs), elle doit :
  1. porter un avertissement explicite indiquant qu’elle est spécifique à ce système ;  
  **template de disclamer**  
    > **⚠️ Convention spécifique au système (`[Nom du système]`)**
    > Les règles de nommage ci-dessous s’appliquent **uniquement** à ce système. Elles complètent — sans les remplacer — les conventions générales du projet.
    >
    > - **Périmètre exact** : `[ex. noms d’actions Input, fichiers de sauvegarde, prefabs UI]`
    > - **Référence centrale** : `[Lien vers la section correspondante dans convention.md]`
    > - **Statut** : `[Actif / En test / Déprécié]
  2. être référencée dans `convention.md` afin que ce fichier reste exhaustif et qu’aucun développeur n’ait à deviner une règle cachée.
- **Templates prêts à copier** : des modèles vides sont disponibles dans `docs/_templates/` (`adr-template.md`, `system-template.md`) pour documenter rapidement sans partir d’une page blanche.
- **Règle générale d’écriture** : privilégiez un langage direct et clair, même imparfait. Mieux vaut une explication franche et comprise immédiatement qu’un texte trop lisse qui laisse un doute — la documentation pourra toujours être affinée plus tard. Les règles de nommage applicables à la doc elle-même sont centralisées dans `convention.md`.

- **Alimentaiton de la doc** : tout au long du dev de votre feature vous devez respecter cette exemple d'alimentation de la doc  et ce pour les raisons suivanes: pour garentire la qualité de code ,éviter les erreurs d'implémentation (implémenter une feature qui n'est pas maintenable/ incohérente avec le reste de la doc )   


## 3. Organisation de la documentation
- **1. Décisions (ADR)** : un fichier court par arbitrage structurant.
- **2. Tutoriels d’utilisation** : guides pratiques par système.
- **3. Implémentation technique** : briques internes, dépendances, invariants, maintenance et extension des tutos.
- **4. Synthèse globale** : index des décisions inter-systèmes (et traçabilité des fonctionnalités si besoin).

## 4. Synthèse de ce document
Sans objet à ce niveau : ce `README` est la racine de la doc et ne consolide pas encore plusieurs systèmes.
( si vous etes perspicace vous avez remarqué que la presentation de la doc suit l'architecture de la doc)

