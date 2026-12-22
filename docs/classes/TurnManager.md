# TurnManager

## Назначение и место в коде

`TurnManager` — компонент сцены, который координирует карточную партию. Он хранит
ссылки на колоды, руки игрока и бота, слоты существ, здоровье сторон и элементы UI,
управляет сменой ходов, добором карт, боевой фазой, пересчётом аур и завершением игры.

Исходный код: [Assets/Scripts/CardGame/TurnManager.cs](../../Assets/Scripts/CardGame/TurnManager.cs).

Класс используется несколькими подсистемами:

- `InputManager` вызывает `UpdateInGameUI`, `RecalculateAuras`, `GetSlotsForSide`;
- `EndTurnButton` запускает `StartBattlePhase`;
- `ChairInteraction` вызывает `StartGame` и управляет паузой через `isGamePaused`;
- `CardAbility` (например, `DrawCardBattlecrie`) вызывает `DrawCardsForSide`;
- `CardDisplay.Die` вызывает `ClearSlotForCard` и `RecalculateAuras`;
- UI-часть партии читает `turn`, `isGameStarted`, `isGamePaused`.

## Публичное состояние

| Поле | Назначение |
|---|---|
| `playerHandManager` | `HandManager` руки игрока; через него идут добор, мана, очистка и показ руки. |
| `botHandManager` | `HandManager` руки бота. |
| `gameOverText` | Текст результата партии; включается и заполняется в `GameOver`. |
| `crosshair` | Объект прицела; скрывается на время экрана результата и боя стула. |
| `inGameUI` | Корневой объект игрового интерфейса партии. |
| `endTurnButton` | Объект кнопки завершения хода. |
| `turn` | Текущая сторона: `true` — игрок, `false` — бот. Меняется в `StartGame` и `EndTurn`. |
| `isGameStarted` | Партия запущена и не завершена. Устанавливается в `StartGame`, сбрасывается в `GameOver`. |
| `isGamePaused` | Партия на паузе; выставляется `ChairInteraction` при вставании/посадке. |

Остальные зависимости (`playerDeck`, `botDeck`, `playerCreatureSlots`,
`botCreatureSlots`, `playerHP`, `botHP`, `cameraControll`, `inputManager` и UI-ссылки)
закрытые, назначаются в инспекторе и напрямую из других систем не используются.

## Публичные методы

| Метод | Назначение | Параметры | Возвращает | Условия вызова, изменения состояния и ошибки |
|---|---|---|---|---|
| `StartGame()` | Сбрасывает поле, руки и колоды, здоровье сторон, выбирает первого ходящего, выдаёт по четыре карты, включает UI и запускает ход бота при необходимости. | — | `void` | Если `isGameStarted == true`, сразу выходит. Останавливает все корутины, очищает слоты и руки, вызывает `DeckManager.ResetDeck`, задаёт `isGamePaused = false`, `isBattling = false`. Требует назначенных менеджеров и объектов сцены; часть обращений к ним не защищена проверками. |
| `EndTurn()` | Передаёт ход другой стороне, восстанавливает ману и добирает карту; при ходе бота запускает `BotTurnRoutine`. | — | `void` | Вне запущенной партии ничего не делает. Меняет `turn`. Не проверяет паузу и флаг боя, поэтому обычно вызывается после боевой фазы. При пустой колоде карта не добавляется. |
| `StartBattlePhase()` | Запускает корутину `BattlePhaseRoutine` для текущей стороны. | — | `void` | Ничего не делает, если партия не запущена или `isBattling == true`. Не проверяет `turn`: запуск только в ход игрока обеспечивает `EndTurnButton`. |
| `ClearSlotForCard(CardDisplay deadCard)` | Ищет карту в слотах бота, затем игрока и обнуляет `LandSlot.currentCardOnSlot` у первого совпадения. | `deadCard` — умирающая карта; допускается `null`. | `void` | Не уничтожает объект карты и не очищает `CardDisplay.currentSlot`. Если совпадения нет, ничего не делает. |
| `UpdateInGameUI()` | Обновляет тексты и полосы HP, ману, подпись и цвет фона хода. | — | `void` | Вне запущенной партии ничего не делает. Каждая UI-ссылка проверяется на `null`. Вызывается из `LateUpdate` и после действий. |
| `ContinueGame()` | Закрывает экран результата и готовит сцену к новой партии: выходит из-за стола, очищает поле и руки, сбрасывает флаги. | — | `void` | Если партия ещё запущена, выходит. Требует `cameraControll != null` и успешного `cameraControll.LeaveTable()`; иначе пишет предупреждение и выходит. Здоровье и колоды здесь не сбрасываются — это делает `StartGame`. |
| `DrawCardsForSide(bool isPlayer, int count)` | Делает `count` попыток добрать карту из колоды выбранной стороны и добавляет результат в руку. | `isPlayer` — `true` для игрока, `false` для бота; `count` — число попыток (отрицательное значение не выполняет цикл). | `void` | Пустая колода возвращает `null`, и такая карта пропускается. Число фактически добранных карт не возвращается. Требует назначенных колоды и `HandManager`. |
| `GetSlotsForSide(bool isPlayer)` | Возвращает слоты существ выбранной стороны. | `isPlayer` — `true` для слотов игрока, `false` для слотов бота. | `List<LandSlot>` | Возвращает внутренний список, а не копию; его изменение меняет состояние поля. Используется для чтения, например в `AdjacentSelfAttackAura` и `InputManager`. |
| `RecalculateAuras()` | Сбрасывает `CardDisplay.currentAttack` к `baseAttack`, применяет `CardAbility.ApplyAura` ко всем картам на поле и обновляет визуал карт. | — | `void` | Обходит слоты обеих сторон. Требует корректных `cardData` и UI-ссылок карт. Не вызывает `RemoveAura`. Вызывается при размещении и гибели карт. |

## Изменения состояния и ошибки

- `StartGame` меняет почти всё состояние партии: здоровье (`playerHP`, `botHP` = 25),
  колоды, руки, слоты, флаги и UI. Повторный вызов во время идущей партии безопасен
  только потому, что метод сразу выходит.
- `EndTurn` не защищён от вызова во время боя или паузы; корректный поток —
  `EndTurnButton` → `StartBattlePhase` → `BattlePhaseRoutine` → `EndTurn`.
- `StartBattlePhase` запускает бой без проверки `turn`, поэтому при прямом вызове
  нужно самостоятельно убедиться, какая сторона должна атаковать.
- `ClearSlotForCard` оставляет `CardDisplay.currentSlot` указывающим на слот;
  после вызова не следует полагаться на это поле у удалённой карты.
- При отсутствии `cameraControll` или при `LeaveTable() == false` метод
  `ContinueGame` не выполняет сброс и пишет предупреждение в лог.
- `GetSlotsForSide` не копирует список: сохранение ссылки на него после изменения
  состава поля может привести к неожиданным результатам.

## Пример использования

Реальный вызов из способности добора (файл `DrawCardBattlecrie.cs`):

```csharp
public override void OnPlay(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager)
{
    turnManager.DrawCardsForSide(sourceCard.isPlayerCard, cardsToDraw);
}
```

Новая система может воспользоваться `GetSlotsForSide`, чтобы найти свободный слот,
и `RecalculateAuras` после изменения поля:

```csharp
foreach (LandSlot slot in turnManager.GetSlotsForSide(true))
{
    if (slot.IsEmpty())
    {
        // разместить карту и вызвать turnManager.RecalculateAuras()
        break;
    }
}
```

## Связанные страницы

- [Обзор подсистем](../subsystems.md)
- [HandManager](HandManager.md)
- [CardDisplay](CardDisplay.md)
- [Сценарий розыгрыша карты](../diagrams/README.md#сценарий-розыгрыш-карты-из-руки)
