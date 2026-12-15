# Профили динамического ценообразования (`dynamicPricingProfile`)

В этой папке лежат профили конфигурации рецептного динамического ценообразования (`default_pricing_profile.yml`, тип прототипа `dynamicPricingProfile`).

## Как формируется динамическая цена

### Роль в `PricingSystem`
- Динамическое ценообразование заменяет только базовый слот `StaticPrice`.
- Поверх него `PricingSystem` по-прежнему суммирует обработчики `PriceCalculationEvent` (заряд батарей, броню, оружие и т.д.), сырьевые материалы (`Material` + `PhysicalComposition`), растворы (`Solution`), стаковую цену (`StackPrice`) и содержимое контейнеров (патроны, платы, детали машин).
- Чтобы избежать двойного учёта, сырьё (`Material` + `PhysicalComposition`) и стаки с `StackPrice > 0` возвращают `0` в динамическом слоте.

### Порядок расчёта базового слота (`ForgeDynamicPricingSystem`)
1. **Режим `DynamicPrice.mode`:** `Disabled` сразу отдаёт `StaticPrice`; `Fixed` берёт `overridePrice` (или `StaticPrice`) и переходит сразу к модификаторам (шаг 5).
2. **Проверки режима `Auto`:** если предмет попадает под `blacklist` активного профиля — откат на `StaticPrice`; если включён `respectZeroStaticPrice` и явно задано `StaticPrice: 0` — итоговая цена слота `0`.
3. **Расчёт по рецептам (`latheRecipe` и подключаемые провайдеры):**
   - Складываются `материалы + реагенты + вложенные предметы` (рекурсивно до `maxRecursionDepth` с защитой от циклов).
   - При `deductEmbeddedSolutionReagents` из стоимости рецепта вычитаются реагенты, уже присутствующие в стартовом растворе готового предмета.
   - Если у предмета несколько рецептов — выбирается **минимальная** стоимость (защита от арбитража).
4. **Базовые корректировки и откаты:**
   - К стоимости рецепта применяются `baseRecipeMultiplier × forge.pricing.recipe_cost_multiplier × DynamicPrice.costMultiplier`, добавляется `DynamicPrice.flatMarkup`, а при `ensureCompositionFloor` цена не опускается ниже стоимости `PhysicalComposition`.
   - Если рецепт не найден — используется `DynamicPrice.overridePrice` или откат на `StaticPrice` (иначе `0`).
5. **Пост-обработка модификаторами (строго по порядку):**
   1. Множитель стороны сделки профиля (`buyMultiplier` / `sellMultiplier` / `appraiseMultiplier`).
   2. YAML-правила (`dynamicPriceModifier` и `profile.modifiers` по возрастанию `order`).
   3. Программные и внешние экономические модификаторы (`IForgePriceModifier` и `ForgePriceModifiersEvent`).
   4. Нижний порог `minPrice` профиля (не применяется к предметам без цены / с `StaticPrice: 0`).
6. **Живая сущность:** поверх результата прототипа дополнительно применяются масштабирование стака (если нет `StackPrice`) и runtime-компонент `DynamicPriceModifier` (например, модификатор печати лата).

### Кеш и торгоматы
- Расчёт прототипа кешируется с учётом контекста (`Side`, грид, станция, рынок) и `EconomyEpoch`; кеш сбрасывается при смене CVar/прототипов или командой `pricinginvalidate`, автоматически обновляя открытые торгоматы.
- Если в платном торгомате итоговая цена предмета получилась `0`, срабатывает стандартная заглушка `20 × MarketModifier`.

## Поля профиля ('DynamicPricingProfile')

### Множители и границы
- `baseRecipeMultiplier` (`1.0`) — базовый множитель себестоимости рецепта.
- `buyMultiplier` (`1.0`) — множитель при покупке (торгоматы и т.п.).
- `sellMultiplier` (`1.0`) — множитель при продаже (карго-паллеты и т.п.).
- `appraiseMultiplier` (`1.0`) — множитель для нейтральной оценки предмета.
- `minPrice` (`0.0`) — минимальный порог цены после всех множителей (не применяется к предметам без цены / с `StaticPrice: 0`).

### Правила расчёта и защиты
- `respectZeroStaticPrice` (`true`) — сохранять цену `0` у прототипов с явным `StaticPrice: price: 0` (если не переопределено через `DynamicPrice`).
- `deductEmbeddedSolutionReagents` (`true`) — вычитать из цены рецепта реагенты, уже присутствующие в стартовом растворе предмета, чтобы избежать двойного учёта.
- `ensureCompositionFloor` (`true`) — не опускать цену ниже стоимости материалов в `PhysicalComposition`.
- `maxRecursionDepth` (`8`) — максимальная глубина расчёта вложенных предметов в рецептах.

### Исключения (откат на `StaticPrice`)
- `blacklist` — фильтр исключений из авто-расчёта (откат на `StaticPrice`) с теми же полями фильтра, что и в `dynamicPriceModifier`: `prototypes`, `parents`, `components`, `tags`, `sizes`, `recipeCategories`, `economyCategories`, `requireAll`. Пример:
```yaml
  blacklist:
    recipeCategories:
    - TradeCrates
    components:
    - WFTradeOrigin
```

## Несколько профилей

- Профили с разными `id` работают как пресеты и **не складываются** — одновременно активен только один профиль, указанный в CVar `forge.pricing.profile` (по умолчанию `ForgeDefaultPricingProfile`).
- При смене `forge.pricing.profile` кеш цен и открытые торгоматы пересчитываются автоматически; если указан несуществующий `id`, система откатывается к `ForgeDefaultPricingProfile`.
- Дублировать `id` нельзя — это вызовет ошибку загрузчика прототипов.

## CVar'ы (`Content.Shared/_Forge/CCVars.Forge.cs`)

- `forge.pricing.dynamic_enabled` (`true`) — включает/отключает динамическое ценообразование по рецептам.
- `forge.pricing.profile` (`ForgeDefaultPricingProfile`) — ID активного `dynamicPricingProfile`.
- `forge.pricing.recipe_cost_multiplier` (`1.0`) — глобальный множитель себестоимости рецептов.
- `forge.pricing.vending_sync_enabled` (`true`) — серверная синхронизация цен в UI торгоматов.

## Точечное переопределение на сущности (`DynamicPrice`)

Компонент `DynamicPrice` позволяет управлять ценой конкретного прототипа:
- `mode`: `Auto` (по умолчанию), `ForceRecipe` (считать по рецепту даже при `StaticPrice: 0`), `Fixed` (фиксированная цена `overridePrice`), `Disabled` (всегда использовать `StaticPrice`).
- `overridePrice` — переопределённая базовая цена (используется в `Fixed` или как запасная, если рецепт не найден).
- `costMultiplier` — индивидуальный множитель стоимости рецепта для этого прототипа.
- `flatMarkup` — фиксированная надбавка к базовой стоимости.
- `economyCategory` — категория для будущих экономических модификаторов.

## Модификаторы для предмета или группы (`dynamicPriceModifier` и `modifiers`)

Модификаторы можно задавать как отдельными прототипами `type: dynamicPriceModifier` в YAML, так и прямо внутри списка `modifiers:` у `dynamicPricingProfile`.

### Поля правила
- `id` *(для встроенных в `modifiers:`)* / `id` прототипа — идентификатор правила (отображается в `pricinginspect` как `Rule:<id>`).
- `enabled` (`true`) — включено ли правило.
- `order` (`0`) — порядок применения (меньше — раньше).
- `profiles` *(только у `dynamicPriceModifier`)* — необязательный список ID профилей (`dynamicPricingProfile`), для которых действует правило (если не задан — действует для всех).
- `sides` — необязательный список сторон сделки: `Appraise`, `Buy`, `Sell`.
- `sources` — необязательный список источников цены: `Recipe`, `StaticFallback`, `ComponentOverride`, `ZeroStaticRespected`, `None`.
- `whitelist` — фильтр, какие предметы попадают под модификатор.
- `blacklist` — фильтр-исключение (если сработал — правило не применяется).
- `multiplier` (`1.0`), `flatDelta` (`0.0`) — множитель и фиксированная добавка к цене.
- `overridePrice` — жёсткая замена цены на указанную (применяется до `multiplier` и `flatDelta`).
- `minPrice`, `maxPrice` — нижняя и верхняя границы цены после применения правила.

### Поля фильтра (`whitelist` / `blacklist`)
- `prototypes` — точные ID сущностей (`EntProtoId`).
- `parents` — ID родительских прототипов (включая `abstract: true`, например `BaseWeaponPistol`).
- `components` — имена компонентов (без суффикса `Component`, например `Gun`, `Armor`).
- `tags` — теги из `TagComponent`.
- `sizes` — размеры из `ItemComponent.Size` (`Tiny`, `Small`, `Normal`, `Large`, `Huge`, ...).
- `recipeCategories` — категории `latheRecipe` победившего рецепта.
- `economyCategories` — значения `DynamicPrice.economyCategory`.
- `requireAll` (`false`) — `false`: достаточно совпадения **хотя бы одного** указанного критерия (`OR`, как в обычном `EntityWhitelist`); `true`: должны совпасть **все** указанные критерии (`AND`).

### Примеры YAML

Модификатор для одного предмета при покупке:
```yaml
- type: dynamicPriceModifier
  id: ForgeSpecialPistolBuyTax
  order: 20
  sides: [ Buy ]
  whitelist:
    prototypes:
    - WeaponPistolLaser
  multiplier: 1.25
  flatDelta: 50
  maxPrice: 1500
```

Модификатор для группы предметов по родителю, компоненту и тегу (с исключением по тегу):
```yaml
- type: dynamicPriceModifier
  id: ForgeMilitaryWeaponsMarkup
  order: 10
  whitelist:
    requireAll: true
    parents: [ BaseWeaponRifle ]
    components: [ Gun ]
    tags: [ WeaponMilitary ]
  blacklist:
    tags: [ Contraband ]
  multiplier: 1.5
```

## Команды отладки (требуется флаг `DEBUG`)

- `pricinginspect <protoId|entityUid> [appraise|buy|sell]` — подробная раскладка цены (рецепт, модификаторы, события/батарея, материалы, растворы, стаки, контейнеры).
- `pricinginvalidate` — ручной сброс кеша цен и обновление открытых торгоматов.
