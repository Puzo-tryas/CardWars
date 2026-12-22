# Обзор подсистем

В собственной логике игры можно выделить пять подсистем. Сторонние скрипты из
`Assets/Samples`, примеры TextMesh Pro и пакеты из `Library` к подсистемам игры
не относятся.

| Подсистема | За что отвечает и где находится код | От каких подсистем зависит |
|---|---|---|
| **Колода и рука** | Хранение и перемешивание колоды, выдача карт, создание и удаление объектов карт в руке, расположение и анимация карт в руке, запас маны, отображение карты и её характеристик. Код: [DeckManager.cs](../Assets/Scripts/CardGame/DeckManager.cs), [DeckVisual.cs](../Assets/Scripts/CardGame/DeckVisual.cs), [HandManager.cs](../Assets/Scripts/CardGame/HandManager.cs), [CardData.cs](../Assets/Scripts/CardGame/CardData.cs), [CardDisplay.cs](../Assets/Scripts/CardGame/CardDisplay.cs). | Данные карт (`CardData`) и список способностей (`CardAbility`), Unity UI и `Transform`; используется менеджером ходов и вводом игрока. |
| **Управление партией и полем** | Запуск и сброс партии, очерёдность ходов, добор карт, мана, выбор карты и размещение её на слоте, анимация выкладывания, боевая фаза, урон игрокам, проверка победы, игровой UI и ввод мышью. Код: [TurnManager.cs](../Assets/Scripts/CardGame/TurnManager.cs), [InputManager.cs](../Assets/Scripts/CardGame/InputManager.cs), [LandSlot.cs](../Assets/Scripts/CardGame/LandSlot.cs), [EndTurnButton.cs](../Assets/Scripts/CardGame/EndTurnButton.cs), [CameraShake.cs](../Assets/Scripts/CardGame/CameraShake.cs). | Колода и рука, `CardDisplay`, `LandSlot`, способности карт, `CameraControll`, Unity Physics и UI. |
| **Способности карт** | Полиморфные эффекты карт: добор при розыгрыше, урон всем вражеским существам при розыгрыше и гибели, усиление атаки от соседей по полю, проверка целесообразности хода для бота. Код: [CardAbility.cs](../Assets/Scripts/CardGame/Abilities/CardAbility.cs), [DrawCardBattlecrie.cs](../Assets/Scripts/CardGame/Abilities/Battlecries/DrawCardBattlecrie.cs), [DamageAllEnemiesBattlecrie.cs](../Assets/Scripts/CardGame/Abilities/Battlecries/DamageAllEnemiesBattlecrie.cs), [DamageAllEnemiesDeathrattle.cs](../Assets/Scripts/CardGame/Abilities/Deathrattles/DamageAllEnemiesDeathrattle.cs), [AdjacentSelfAttackAura.cs](../Assets/Scripts/CardGame/Abilities/Auras/AdjacentSelfAttackAura.cs). | `CardData` хранит список способностей; реализация зависит от `CardDisplay`, `LandSlot` и `TurnManager`, а через него — от колоды и руки. |
| **Игрок и таверна** | Перемещение игрока от первого лица, вращение камеры, взаимодействие с предметами и стулом, посадка и вставание из-за стола, пауза партии, наклон и падение стула, QTE. Код: [PlayerController.cs](../Assets/Scripts/Player/PlayerController.cs), [CameraControll.cs](../Assets/Scripts/Player/CameraControll.cs), [ChairInteraction.cs](../Assets/Scripts/Tavern/ChairInteraction.cs), [ChairController.cs](../Assets/Scripts/Tavern/ChairController.cs). | `TurnManager`, `HandManager`, Unity Input, Physics и UI; камера также использует `ChairController` для ограничения обзора. |
| **NPC и навигация** | Случайное движение NPC по NavMesh с паузами, анимация ходьбы по скорости агента, диагностика наличия NavMesh. Код: [NPCMove.cs](../Assets/Scripts/Tavern/NPCMove.cs), [NPCAnimation.cs](../Assets/Scripts/Tavern/NPCAnimation.cs), [CheckNavMesh.cs](../Assets/Scripts/Tavern/CheckNavMesh.cs). | Unity AI Navigation и `Animator`; прямых ссылок на карточную систему нет. |

## Подсистемы, выбранные для UML

Для диаграмм классов выбраны первые три подсистемы, потому что они составляют
основную игровую механику и связаны общими классами:

1. **[Колода и рука](diagrams/README.md#колода-и-рука)** — `DeckManager`, `DeckVisual`,
   `HandManager`, `CardData`, `CardDisplay` и список карт.
2. **[Управление партией и полем](diagrams/README.md#управление-партией-и-полем)** —
   `TurnManager`, `InputManager`, `LandSlot`, `EndTurnButton` и зависимости от руки и колоды.
3. **[Способности карт](diagrams/README.md#способности-карт)** — `CardAbility` и четыре
   реализующие её способности.

## Общие классы

Для отдельных страниц выбраны три класса, которые используются в нескольких подсистемах:

- **[TurnManager](classes/TurnManager.md)** — связывает колоду, руку, поле, бой, способности,
  таверну и UI; используется вводом, кнопкой хода, посадкой за стол и способностями.
- **[HandManager](classes/HandManager.md)** — используется менеджером ходов (игрок и бот),
  вводом игрока, взаимодействием со стулом и (через `TurnManager`) способностями.
- **[CardDisplay](classes/CardDisplay.md)** — представляет карту в руке, на поле и в бою;
  с ним работают `HandManager`, `InputManager`, `TurnManager`, `LandSlot` и способности.

## Как устроено взаимодействие подсистем

- `ChairInteraction.SitDown` запускает `TurnManager.StartGame`, а `StandUp` ставит партию
  на паузу и скрывает интерфейс партии.
- В начале хода `TurnManager` восстанавливает ману через `HandManager.RefreshMana`
  и добирает карту через `DeckManager.DrawCard`.
- `InputManager` обрабатывает нажатия, проверяет слот через `LandSlot.IsEmpty`,
  списывает ману через `HandManager.SpendMana` и размещает карту через
  `InputManager.MoveCardToSlot`.
- `MoveCardToSlot` записывает карту в `LandSlot.currentCardOnSlot`, вызывает
  `TurnManager.RecalculateAuras`, запускает `CardAbility.OnPlay` и `CardAbility.ApplyAura`,
  затем анимирует перемещение карты.
- Бот в `TurnManager.BotTurnRoutine` действует через те же `HandManager` и
  `InputManager.MoveCardToSlot`, а заклинания разыгрывает вызовом `CardAbility.OnPlay`.
- Боевая фаза `TurnManager.BattlePhaseRoutine` вызывает `CardDisplay.TakeDamage`;
  гибель карты через `CardDisplay.Die` освобождает слот и запускает эффекты смерти.

## Ограничения текущей реализации

Ниже — особенности, которые важно учитывать при расширении системы и которые
нужно называть при использовании методов. Это замечания по исходникам, не
подтверждённые запуском; исправления в рамках практической работы не вносились.

- `InputManager.PlayCard` проверяет только `turnManager.turn`. Проверка того, что
  карта выбрана и слот свободен, находится в `InputManager.Update` перед вызовом;
  при прямом вызове `PlayCard` или `MoveCardToSlot` вызывающий код обязан сам
  проверить `isGameStarted`, `isGamePaused`, флаг боя и занятость слота.
- `InputManager.MoveCardToSlot` не проверяет, пуст ли слот, и обращается к
  `card.cardData.abilities` без проверки на null. При ручном вызове нужны
  корректные `cardData` и список способностей.
- При выкладывании карты `TurnManager.RecalculateAuras` вызывается до цикла
  `OnPlay`/`ApplyAura`, а затем `ApplyAura` вызывается для новой карты ещё раз.
  Для `AdjacentSelfAttackAura` это может удвоить прибавку к атаке до следующего
  пересчёта аур.
- `HandManager.GetCardsInHand`, `DeckManager.GetCardsInDeck` и
  `TurnManager.GetSlotsForSide` возвращают внутренние изменяемые коллекции, а не
  копии. Их изменение в обход методов менеджеров нарушает инварианты.
- `HandManager.SpendMana` не запрещает отрицательную величину: при отрицательном
  `amount` проверка `currentMana >= amount` пройдёт и мана увеличится.
- `CardDisplay.RefreshVisuals` обращается к `cardData.cardType` до проверки на null
  и требует назначенных `manaText`, `attackText`, `healthText`;
  `CardDisplay.ApplyCardData` также требует `nameText`.
- `CardAbility.RemoveAura` не переопределён ни одной текущей способностью; ауры
  пересчитываются сбросом атаки к базовой в `TurnManager.RecalculateAuras`.
- Файл `DamageAllEnemiesBattlecrie.cs` объявляет класс `DamageAllEnemiesOnPlay`;
  в коде и документации используется имя класса.
- В `ChairController` завершение QTE проверяется условием `currentQte >= 5`,
  а не сравнением с `maxQte`; при значении `maxQte`, отличном от 5, текст и
  условие завершения разойдутся.
- `TurnManager.StartBattlePhase` не проверяет `turn`; ограничение «только в ход
  игрока» обеспечивает `EndTurnButton`. `TurnManager.EndTurn` также не проверяет
  флаг боя и паузу, поэтому его прямой вызов несвоевременен.
