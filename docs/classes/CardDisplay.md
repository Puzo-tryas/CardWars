# CardDisplay

## Назначение и место в коде

`CardDisplay` — компонент экземпляра карты (префаба). Он хранит ссылку на
`CardData`, базовые и текущие характеристики, состояние карты на поле, ссылки на
UI-элементы, обновляет отображение и обрабатывает урон, гибель и связанные анимации.

Исходный код: [Assets/Scripts/CardGame/CardDisplay.cs](../../Assets/Scripts/CardGame/CardDisplay.cs).

Класс используется:

- `HandManager` — создаёт экземпляр и вызывает `ApplyCardData`;
- `InputManager` — читает состояние карты, меняет подсветку, применяет `ApplyCardData`
  к карте-осмотру, а `MoveCardToSlot` записывает `isPlayedOnField` и `currentSlot`;
- `TurnManager` — читает `currentAttack`, вызывает `RefreshVisuals` и `ClearSlotForCard`;
- `LandSlot` — хранит ссылку на карту в `currentCardOnSlot`;
- `CardAbility` — реализация способностей вызывает `TakeDamage` и меняет `currentAttack`.

## Публичное состояние

| Поле | Назначение |
|---|---|
| `cardData` | Данные карты (имя, тип, стоимость, характеристики, способности). |
| `isPlayerCard` | Принадлежность карты игроку; способности используют её для выбора стороны. По умолчанию `true`. |
| `isPlayedOnField` | Карта уже выложена на поле; выставляется в `InputManager.MoveCardToSlot`. |
| `baseAttack`, `baseHP` | Базовая атака и базовое здоровье из `CardData`; к `baseAttack` возвращается атака при пересчёте аур. |
| `currentSlot` | Слот поля, в котором находится карта; выставляется в `InputManager.MoveCardToSlot`. |
| `currentMana`, `currentAttack`, `currentHealth` | Текущие стоимость, атака и здоровье; меняются при применении данных, аурах и уроне. |
| `manaText`, `attackText`, `healthText`, `nameText` | Ссылки на текстовые поля UI карты. |
| `cardArtImage` | Изображение карты; заменяется спрайтом из `cardData.cardArt`, если оба заданы. |

## Публичные методы

| Метод | Назначение | Параметры | Возвращает | Условия вызова, изменения состояния и ошибки |
|---|---|---|---|---|
| `ApplyCardData(CardData newData)` | Задаёт данные карты, начальные и текущие характеристики, изображение и вызывает `RefreshVisuals`. | `newData` — данные карты; должен быть не `null`. | `void` | Требует `nameText`, `manaText`, `attackText`, `healthText`. `currentMana`, `baseAttack`, `baseHP`, `currentAttack`, `currentHealth` перезаписываются значениями из `newData`. Изображение обновляется только при наличии `cardArt` и `cardArtImage`. |
| `TakeDamage(int damage)` | Уменьшает `currentHealth`, обновляет UI; при здоровье 0 или ниже вызывает `Die`. | `damage` — урон; отрицательное значение увеличит здоровье. | `void` | Если `isDying == true`, вызов игнорируется. При выживании запускает анимацию вспышки и встряски. После смертельного урона объект будет уничтожен корутиной. |
| `Die()` | Освобождает слот, вызывает `OnDeath` и `RemoveAura` всех способностей, пересчитывает ауры и запускает анимацию гибели. | — | `void` | Повторный вызов во время анимации ничего не делает. Находит `TurnManager` через `FindFirstObjectByType`; без него слот и ауры не пересчитываются. Уничтожение объекта отложено на `deathShrinkDuration`. |
| `RefreshVisuals()` | Обновляет тексты маны, атаки и здоровья, скрывает атаку/здоровье у не-существ, подсвечивает изменения. | — | `void` | Требует `cardData`, `manaText`, `attackText`, `healthText`. Здоровье ниже базового — красное, выше — зелёное; повышенная атака — зелёная. |
| `UpdatePlayableHighlight(bool canPlay)` | Красит стоимость карты в зелёный/серый или сбрасывает цвет у карты на поле. | `canPlay` — можно ли разыграть карту. | `void` | При отсутствии `manaText` ничего не делает. Для `isPlayedOnField` цвет всегда белый. Сам метод не проверяет ману и ход. |

## Изменения состояния и ошибки

- `ApplyCardData` полностью перезаписывает текущие характеристики, поэтому
  повторное применение данных сбрасывает накопленный урон и изменения атаки.
- `TakeDamage` не ограничивает здоровье снизу: оно может стать отрицательным, и
  тогда сразу вызывается `Die`. Отрицательный урон увеличивает здоровье.
- `Die` ищет `TurnManager` в сцене, а не получает его параметром. Если в сцене
  несколько менеджеров или его нет, поведение зависит от результата поиска.
- Во время анимации гибели объект ещё существует, но `isDying` уже `true`,
  поэтому повторный урон не обрабатывается.
- `RefreshVisuals` и `ApplyCardData` предполагают, что UI-ссылки назначены в префабе;
  отсутствие `manaText`/`attackText`/`healthText`/`nameText` приводит к ошибке.

## Пример использования

Вызов из боевой фазы `TurnManager.BattlePhaseRoutine`:

```csharp
CardDisplay defendingCard = defenderSlot.currentCardOnSlot;
int defenderAttack = defendingCard.currentAttack;

defendingCard.TakeDamage(attackDamage);

if (attackingCard != null)
{
    attackingCard.TakeDamage(defenderAttack);
}
```

Другой пример — создание крупного осмотра карты в `InputManager.CreateInspectPreview`:

```csharp
CardDisplay previewDisplay = inspectPreviewObj.GetComponent<CardDisplay>();
previewDisplay.ApplyCardData(sourceCard.cardData);
previewDisplay.currentMana = sourceCard.currentMana;
previewDisplay.currentAttack = sourceCard.currentAttack;
previewDisplay.currentHealth = sourceCard.currentHealth;
previewDisplay.RefreshVisuals();
```

## Связанные страницы

- [Обзор подсистем](../subsystems.md)
- [TurnManager](TurnManager.md)
- [HandManager](HandManager.md)
- [Сценарий розыгрыша карты](../diagrams/README.md#сценарий-розыгрыш-карты-из-руки)
