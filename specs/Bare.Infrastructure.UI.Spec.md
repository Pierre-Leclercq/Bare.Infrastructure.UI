# Bare.Infrastructure.UI - Spécification Initiale

## Objectif
Assembler des widgets TUI simples en s’appuyant sur les primitives et controls.

## Portage / extraction
- Extraire les widgets UI génériques présents dans BareSync pour les rendre réutilisables.
- Réutiliser les patterns BareTextUI (composition d’écran, navigation) en API stable d’infrastructure.

## Surface API MVP
- `SelectionMenu.ReadSelection(...)`
  - Affiche un titre + options.
  - Lit un choix utilisateur.
  - Retourne index sélectionné, sinon `-1`.
- `InfrastructureUiIdentity` : identifiant constant.

## Surface API enrichie
- `MenuDigitParser`
  - Mapping d’une touche/char vers un choix numérique borné.
  - Support de la touche `ESC` vers `0` quand autorisé.
- `Pager<T>`
  - Pagination déterministe (`Next`, `Previous`, `GoTo`, `MapSelectionToIndex`).
  - Extraction du widget de pagination BareSync.Tui vers une lib réutilisable.
- `ITextScreen` / `TextScreenModel` / `ScreenComposer`
  - Modèle d’écran à sections (`Header`, `BodyLines`, `FooterLines`).
  - Rendu ordonné dans `IUiOutput` avec clear optionnel.
- `SelectionMenu`
  - Intègre `MenuDigitParser` pour la sélection mono-caractère.
  - Fallback `int.TryParse` pour entrées multi-chiffres.

## Contraintes
- Aucun couplage métier BareSync/BareGridCrawler.
- Comportement simple, stable, facilement testable.
- API portable et déterministe pour tests mémoire.
