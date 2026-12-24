# Guide de contribution

Ce guide pose les règles de base pour travailler à plusieurs sur le dépôt sans écraser le travail des autres. On part de zéro : suivez simplement ces étapes à chaque tâche.

## 1. Branches Git : nommer par tâche, pas par personne
On ne met **jamais son pseudo** sur une branche (ex. ~~`thomas-fix`~~, ~~`lea-dev`~~) : une branche décrit **ce qu’elle fait**, pas qui la code.

Format obligatoire : `type/description-courte` (en minuscules, sans accents, avec des tirets)
- `feat/input-interaction` : nouvelle fonctionnalité
- `fix/save-null-reference` : correction de bug
- `docs/save-system-adr` : ajout ou mise à jour de documentation
- `refactor/menu-buttons` : réorganisation de code sans changer le comportement

> **Règle d’or** : on ne travaille jamais directement sur `main`. On crée une branche depuis `main`, puis on ouvre une Pull Request (PR) pour fusionner.

## 2. Commits : courts et lisibles
Un commit = un changement cohérent. Format : `type(système): ce que ça change`
- `feat(input): add interact action binding`
- `fix(save): prevent overwrite on empty slot`
- `docs(input): explain why Input System was chosen`

## 3. Code et commentaires (rappel rapide)
- Respecter les règles de nommage de [`convention.md`](docs/convention.md).
- Les commentaires expliquent le **pourquoi** (contrainte, piège, contournement), pas le *quoi* évident.

## 4. Avant d’ouvrir une Pull Request (Definition of Done)
- [ ] Le projet compile et la scène concernée fonctionne sans erreur nouvelle.
- [ ] La branche ne contient pas de fichiers temporaires ou de modifs hors sujet.
- [ ] Si le comportement d’un système change ou qu’une dépendance est ajoutée, sa doc est mise à jour (ou un ticket doc est créé).