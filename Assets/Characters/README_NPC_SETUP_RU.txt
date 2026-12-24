Анимация NPC в таверне (CardWars)
=================================

Что уже сделано:
- Assets/Characters/Animations/TavernNPC.controller — контроллер Idle/Walking
  с float-параметром Speed (порог 0.1).
- Assets/Scripts/Tavern/NPCAnimation.cs — переключает Idle/Walking по скорости
  NavMeshAgent, отключает root motion и добавляет процедурное оглядывание
  (поворот корпуса и головы), пока NPC стоит на месте.
- Assets/Editor/TavernNpcSetup.cs — меню для быстрой замены персонажей.

Как применить в сцене (SampleScene):
1. Дождись, пока Unity перекомпилирует скрипты.
2. В меню сверху: CardWars -> Tavern NPCs -> Replace Characters With Hodaart.
   Скрипт найдёт NPC1..NPC4 (объекты с NPCMove/NPCAnimation), заменит их
   дочерние модели на Character 01..04 из Hodaart, назначит контроллер
   TavernNPC.controller, выключит Apply Root Motion и выставит паузы 3–7 сек.
3. Сохрани сцену (Ctrl+S) и нажми Play.

Ручная настройка (если не хочешь использовать меню):
- Перетащи префаб Character XX из
  Assets/Hodaart/HodaartLowPolyCharacterCollection3/Prefabs внутрь NPC1..NPC4
  (локальные Position/Rotation = 0, Scale = 1).
- На дочернем объекте Animator: Controller = TavernNPC.controller,
  Apply Root Motion = выкл.
- На корне NPC: NavMeshAgent + NPCMove + NPCAnimation (уже есть).
- NavMesh должен быть запечён под сцену.

Настройки на объекте NPC:
- NPCAnimation: walkAnimationSpeed (подгонка темпа шага под скорость агента),
  lookAround, lookYaw, lookTurnSpeed, lookDelayMin/Max, lookTorsoShare.
- NPCMove: radius (радиус блуждания), minWait/maxWait (паузы),
  NavMeshAgent.speed — скорость ходьбы.

Если персонаж стоит не на полу или не того размера — поправь локальный
Position/Scale дочернего префаба.
