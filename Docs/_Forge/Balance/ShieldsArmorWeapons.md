# Баланс: корабельные щиты и орудия, броня мобов, стрелковое оружие

Снимок прототипов ветки `port_wolfgate` (на 2026-12-06). Данные собраны скриптом: загружены все `Resources/Prototypes/**/*.yml`,
наследование (`parent`) разрешено с глубоким слиянием компонентов. Игра не запускалась, значения из игры не снимались.

## Как считалось (и чему не стоит верить слепо)

- **Урон щиту** = сумма *всех* типов урона снаряда, включая `Structural` (код: `ShipShieldsSystem.Emitter.cs`,
  `GetProjectileShieldDamage`; множителей по типам в YAML нет). Реген щита — `healPerSecond`, перегруз при `Damage > damageLimit`
  выключает щит на `damageOverloadTimePunishment` секунд (с поправкой на размер превышения).
- **Устойчивый DPS** корабельного орудия = урон выстрела × темп; для очередей `(выстрелов−1)/burstFireRate + burstCooldown`.
  Это модель «щит под непрерывным огнём»: альфа-удар по `damageLimit` и промахи не учтены.
- Урон снаряда наследуется слиянием по ключам: у всех потомков `BaseBullet` есть лишние `Piercing 14` (и `Blunt 7`
  у корабельных). Авторы местами явно зануляют их (`Blunt: 0`), так что это реальное поведение, но, возможно, нежелательное.
- Лазеры-хитсканы (`HitscanBasicDamage`): считаю, что щит принимает их так же, как снаряды. **Не проверено в коде.**
- Броня: порядок применения — сначала `flatReductions`, потом `coefficients` (`DamageSpecifier.cs:154-157`).
  Покрытие (`coverage`: торс/руки/ноги), бронебойность и резисты видов (`DamageModifierSet`) не моделировались.
- Люди: `Critical 100`, `Dead 200`.

---

## 1. Корабельные щиты

Эталоны тиров (из комментария в `_Forge/.../Shields/shield_generators.yml`):

| Тир | Лимит | Реген/с | Время полного регена |
|---|---:|---:|---:|
| T1 | 50 000 | 500 | 100 с |
| T2 | 100 000 | 1 000 | 100 с |
| T3 | 180 000 | 1 800 | 100 с |
| T4 | 300 000 | 3 000 | 100 с |
| T5 (Левиафаны) | 560–650 тыс. | 2 800–5 200 | 112–215 с |

Полная таблица (57 прототипов, отсортирована по лимиту):

### Таблица щитов (`ShipShieldEmitter`)

| Прототип | Метка | Лимит урона | Реген/с | Время полного регена, с | damageExp | Draw base/max | Штраф перегруза, с | Collision× |
|---|---|---:|---:|---:|---:|---|---:|---:|
| `ShieldGeneratorFSG85E` | tier 1 | 38 000 | 460 | 83 | 1.11 | 14 000/48 000 | 48 | 0.5 |
| `ShieldGeneratorFSG90R` | tier 1 | 44 000 | 590 | 75 | 1.06 | 18 000/54 000 | 50 | 0.6 |
| `ShieldGeneratorFSG100` | tier 1 | 50 000 | 500 | 100 | 1.05 | 20 000/60 000 | 60 | 0.5 |
| `ShieldGeneratorSmall` |  | 62 500 | 625 | 100 | 1.05 | 20 000/60 000 | 60 | 0.5 |
| `ShieldGeneratorForgeUsspKerch` | tier 3 | 64 800 | 1 377 | 47 | 1.09 | 36 000/108 000 | 125 | 0.4 |
| `ShieldGeneratorFSG110P` | tier 1 | 67 500 | 450 | 150 | 1.05 | 22 000/63 000 | 75 | 0.5 |
| `ShieldGeneratorFSG355S` | tier 2 | 72 000 | 880 | 82 | 0.97 | 43 000/118 000 | 108 | 0.5 |
| `ShieldGeneratorForgeViperKite` | tier 3 | 72 900 | 1 539 | 47 | 1.09 | 49 440/148 320 | 97 | 0.4 |
| `ShieldGeneratorForgeUllmanLockbox` | tier 3 | 76 950 | 1 377 | 56 | 1.09 | 36 000/118 000 | 123 | 0.4 |
| `ShieldGeneratorForgeRenegateSkullDebt` | tier 3 | 81 000 | 1 863 | 43 | 1.09 | 51 840/155 520 | 63 | 0.4 |
| `ShieldGeneratorForgeUsspHeavy` | tier 3 | 86 400 | 1 683 | 51 | 1.06 | 40 500/121 500 | 92 | 0.4 |
| `ShieldGeneratorForgeUsspCollision` | tier 3 | 86 400 | 1 377 | 63 | 1.0 | 46 350/139 050 | 181 | 0.4 |
| `ShieldGeneratorFSG330R` | tier 2 | 88 000 | 1 180 | 75 | 1.08 | 44 000/130 000 | 80 | 0.5 |
| `ShieldGeneratorFSG160C` | tier 2 | 90 000 | 900 | 100 | 1.06 | 38 000/114 000 | 92 | 0.3 |
| `ShieldGeneratorFSG250C` | tier 2 | 90 000 | 900 | 100 | 1.05 | 42 000/110 000 | 92 | 0.3 |
| `ShieldGeneratorForgeRenegateHeavy` | tier 3 | 91 800 | 2 277 | 40 | 1.06 | 58 320/174 960 | 46 | 0.4 |
| `ShieldGeneratorFSG195L` | tier 2  linear load | 92 000 | 920 | 100 | 1.03 | 38 000/115 000 | 80 | 0.5 |
| `ShieldGeneratorForgeViperHeavy` | tier 3 | 97 200 | 1 881 | 52 | 1.06 | 55 620/166 860 | 71 | 0.4 |
| `ShieldGeneratorForgeViperCollision` | tier 3 | 97 200 | 1 539 | 63 | 1.0 | 63 654/190 962 | 140 | 0.4 |
| `ShieldGeneratorFSG220` | tier 2 | 100 000 | 1 000 | 100 | 1.05 | 40 000/120 000 | 80 | 0.5 |
| `ShieldGeneratorFSG305V` | tier 2  APC-scaled heal | 102 000 | 900 | 113 | 1.05 | 45 000/128 000 | 80 | 0.5 |
| `ShieldGeneratorForgeUllmanHeavy` | tier 3 | 102 600 | 1 683 | 61 | 1.06 | 40 500/132 840 | 91 | 0.4 |
| `ShieldGeneratorForgeUllmanCollision` | tier 3 | 102 600 | 1 377 | 75 | 1.0 | 46 350/152 023 | 178 | 0.4 |
| `ShieldGeneratorFSG600C` | tier 3 | 108 000 | 1 620 | 67 | 1.0 | 61 800/198 000 | 165 | 0.4 |
| `ShieldGeneratorForgeRenegateCollision` | tier 3 | 108 000 | 1 863 | 58 | 1.0 | 66 744/200 232 | 91 | 0.4 |
| `ShieldGeneratorForgeTSFCollision` | tier 3 | 118 000 | 1 782 | 66 | 1.0 | 66 744/200 232 | 124 | 0.4 |
| `ShieldGeneratorForgeEmpireCollision` | tier 3 | 118 000 | 1 782 | 66 | 1.0 | 66 744/200 232 | 124 | 0.4 |
| `ShieldGeneratorForgeTSFHeavy` | tier 3 | 118 800 | 2 178 | 55 | 1.06 | 58 310/174 960 | 63 | 0.4 |
| `ShieldGeneratorForgeEmpireHeavy` | tier 3 | 118 800 | 2 178 | 55 | 1.06 | 58 310/174 960 | 63 | 0.4 |
| `ShieldGeneratorMedium` | ADS/TSF ONLY  SCI VOUCHER SHIPS ONLY | 125 000 | 1 250 | 100 | 1.05 | 40 000/120 000 | 80 | 0.5 |
| `WFReaverHubShieldGenerator` | REAVER HUB | 125 000 | 1 250 | 100 | 1.05 | 40 000/120 000 | 80 | 0.5 |
| `ShieldGeneratorFSG275P` | tier 2  partial absorption | 130 000 | 780 | 167 | 1.04 | 42 000/122 000 | 100 | 0.5 |
| `ShieldGeneratorPOIBio` | POI ONLY | 150 000 | 650 | 231 | 1 | 80 000/150 000 | 65 | 0.0 |
| `ShieldGeneratorFSG420` | tier 3 | 180 000 | 1 800 | 100 | 1.06 | 60 000/180 000 | 120 | 0.4 |
| `ShieldGeneratorT3Reference` | Guidebook Reference | 180 000 | 1 500 | 120 | 1.05 | 60 000/180 000 | 120 | 0.4 |
| `ShieldGeneratorForgeUsspPrismatic` | tier 3 | 187 200 | 1 224 | 153 | 1.05 | 49 500/148 500 | 165 | 0.4 |
| `ShieldGeneratorForgeTSFSagitta` | tier 3 | 198 000 | 1 386 | 143 | 1.08 | 58 320/174 960 | 81 | 0.4 |
| `ShieldGeneratorForgeEmpireSignum` | tier 3 | 198 000 | 1 386 | 143 | 1.08 | 58 320/174 960 | 81 | 0.4 |
| `ShieldGeneratorForgeViperPrismatic` | tier 3 | 210 600 | 1 368 | 154 | 1.05 | 67 980/203 940 | 127 | 0.4 |
| `ShieldGeneratorForgeUllmanPrismatic` | tier 3 | 222 300 | 1 224 | 182 | 1.05 | 49 500/162 360 | 162 | 0.4 |
| `ShieldGenerator` | ADS ONLY | 225 000 | 2 250 | 100 | 1.05 | 60 000/180 000 | 120 | 0.5 |
| `ShieldGeneratorFSG470P` | tier 3 | 234 000 | 1 440 | 162 | 1.05 | 66 000/174 000 | 150 | 0.4 |
| `ShieldGeneratorForgeRenegatePrismatic` | tier 3 | 234 000 | 1 656 | 141 | 1.05 | 71 280/213 840 | 82 | 0.4 |
| `ShieldGeneratorTSFCapital` | TSF CAPITAL ONLY | 240 000 | 2 100 | 114 | 1.03 | 80 000/240 000 | 140 | 0.05 |
| `ShieldGeneratorForgeTSFPrismatic` | tier 3 | 257 400 | 1 584 | 162 | 1.05 | 71 280/213 840 | 112 | 0.4 |
| `ShieldGeneratorForgeEmpirePrismatic` | tier 3 | 257 400 | 1 584 | 162 | 1.05 | 71 280/213 840 | 112 | 0.4 |
| `ShieldGeneratorFSG870R` | tier 4 | 264 000 | 3 540 | 75 | 1.05 | 82 000/246 000 | 170 | 0.4 |
| `ShieldGeneratorPOI` | POI ONLY | 300 000 | 3 000 | 100 | 1 | 100 000/300 000 | 200 | 0.0 |
| `WFAsfShieldGenerator` | POI ONLY | 300 000 | 3 000 | 100 | 1 | 100 000/300 000 | 200 | 0.0 |
| `ShieldGeneratorFSG900P` | tier 4 | 390 000 | 2 250 | 173 | 0.97 | 100 000/300 000 | 240 | 0.3 |
| `ShieldGeneratorFSG950M` | tier 4 | 465 000 | 1 020 | 456 | 0.93 | 118 000/354 000 | 200 | 0.3 |
| `WFLatticeAnchorShield` | Lattice | 500 000 | 2 000 | 250 | 1 | 80 000/150 000 | 30 | 0.0 |
| `ShieldGeneratorForgeMedusaVeil` | tier 5  Leviathan | 560 000 | 3 000 | 187 | 1.02 | 120 000/360 000 | 170 | 0.35 |
| `ShieldGeneratorForgeWormCoil` | tier 5  Leviathan | 580 000 | 2 800 | 207 | 1.0 | 125 000/375 000 | 180 | 0.25 |
| `ShieldGeneratorForgeDrakeMantle` | tier 5  Leviathan | 650 000 | 5 200 | 125 | 0.95 | 130 000/390 000 | 140 | 0.35 |

---

## 2. Корабельные орудия

Источники: `_Mono/Entities/SpaceArtillery/**`, `_Forge/Entities/Objects/ShuttleWeapons/**`, `_WF/**`.
Варианты `Portable`, `Infinite`, `Station` опущены (отличаются скоростью снаряда/магазином).

### Таблица корабельных орудий (по убыванию устойчивого DPS по щиту)

| Орудие | Цена | Урон щиту за выстрел | Темп | Устойч. DPS | Энергия/выстрел | Время пробоя T1 / T2 / T3 / Anvil |
|---|---:|---:|---|---:|---:|---|
| `WeaponTurretCharonReload` | 30000 | 14014 | 3/s | 42042 |  | 1с / 2с / 4с / 11с |
| `WeaponTurretRAC30` | 1000 | 220 | 25/s | 5500 |  | 10с / 22с / 49с / 104с |
| `WeaponTurretAC-35` | 3000 | 300 | 14/s | 4200 |  | 14с / 31с / 75с / 146с |
| `WeaponLaserTurretApollo` | 15000 | 115 | 25/s | 2875 | 150 | 21с / 53с / 167с / 251с |
| `WeaponTurretHades` | 30000 | 14314 | burst 2@2/s cd10 | 2726 | 6000 | 22с / 58с / 194с / 273с |
| `WeaponLaserTurretFlayer` | 25000 | 105 | 25/s | 2625 | 25 | 24с / 62с / 218с / 290с |
| `WeaponTurretAk820` | 16000 | 700 | 3.5/s | 2450 |  | 26с / 69с / 277с / 325с |
| `WeaponTurretCyrexa` | 15000 | 12264 | burst 2@2/s cd10 | 2336 |  | 27с / 75с / 336с / 353с |
| `WeaponTurretM25` | 1500 | 356 | 5/s | 1780 | 100 | 39с / 128с / — / 612с |
| `WeaponTurretVanquisher` | 21200 | 439 | burst 72@14/s cd15 | 1575 |  | 47с / 174с / — / 838с |
| `WeaponTurretType35` | 2000 | 3096 | 0.5/s | 1548 | 500 | 48с / 182с / — / 881с |
| `WeaponTurretCerberus` | 2000 | 3096 | 0.5/s | 1548 | 500 | 48с / 182с / — / 881с |
| `WeaponTurretBofors` | 15000 | 14314 | 0.1/s | 1431 |  | 54с / 232с / — / 1131с |
| `WeaponTurretThanatos` | 120000 | 14014 | burst 2@2/s cd20 | 1367 | 1500 | 58с / 272с / — / 1340с |
| `WeaponTurretL85Autocannon` | 250 | 110 | 12/s | 1320 |  | 61с / 312с / — / 1550с |
| `WeaponTurretType54` | 4000 | 62 | 20/s | 1240 | 450 | 68с / 417с / — / 2114с |
| `WeaponTurretKaragil` | 8500 | 12264 | 0.1/s | 1226 |  | 69с / 442с / — / 2257с |
| `WeaponTurretTarnyxReloadAP` | 10000 | 16064 | 0.066/s | 1060 |  | 89с / 1667с / — / 11625с |
| `WeaponLaserTurretL1Phalanx` | 3000 | 70 | 15/s | 1050 | 25 | 91с / 2000с / — / 15500с |
| `WeaponTurretDrakeApolloMk2` | 22000 | 250 | 4/s | 1000 | 150 | 100с / — / — / — |
| `WeaponTurretScylla` | 50000 | 136 | burst 35@15/s cd4.5 | 703 | 200 | 246с / — / — / — |
| `WeaponTurretCharon` | 30000 | 14014 | 0.05/s | 701 | 1500 | 249с / — / — / — |
| `WeaponTurretLeviathan` | 35000 | 14014 | 0.05/s | 701 | 15000 | 249с / — / — / — |
| `WeaponTurretPaladin` | 24500 | 889 | burst 4@3/s cd5 | 593 |  | 538с / — / — / — |
| `WeaponTurretAK570` | 650 | 140 | burst 2@10/s cd0.4 | 560 |  | 833с / — / — / — |
| `WeaponTurretReaper` | 1500000 | 8150 | 0.066/s | 538 | 500 | 1316с / — / — / — |
| `WeaponTurretDymere` | 50000 | 621 | 0.75/s | 466 | 2400 | — / — / — / — |
| `WeaponTurretTorpedoEntropy` | 5000 | 4421 | 0.1/s | 442 | 4000 | — / — / — / — |
| `WeaponTurretAdderScattercannon` | 250 | 80 | 5/s | 400 | 15 | — / — / — / — |
| `WeaponTurretScythe` | 40000 | 251 | burst 3@20/s cd2 | 359 | 300 | — / — / — / — |
| `WeaponTurretVanyk` | 4000 | 439 | 0.8/s | 351 |  | — / — / — / — |
| `WFAsfTurretFlutter` | 3500 | 250 | burst 3@12/s cd2 | 346 | 300 | — / — / — / — |
| `WFLatticeWardenLance` | 0 | 161 | burst 10@10/s cd4 | 329 | 100 | — / — / — / — |
| `WeaponTurretTartarus` | 175000 | 721 | 0.4/s | 288 | 5000 | — / — / — / — |
| `WeaponTurretFragment` | 20000 | 270 | 1/s | 270 | 1000 | — / — / — / — |
| `WeaponTurretDravonFlak` | 900 | 177 | 1.5/s | 266 |  | — / — / — / — |
| `WFAsfTurretHummingbird` | 17500 | 570 | 0.4/s | 228 | 10000 | — / — / — / — |
| `WeaponTurretSunder` | 30000 | 185 | 1.2/s | 222 | 500 | — / — / — / — |
| `WeaponTurretType241` | 50000 | 114 | burst 136@13/s cd60 | 220 | 300 | — / — / — / — |
| `WeaponTurretCyrexaHomingCluster` | 15000 | 1014 | burst 2@2/s cd10 | 193 |  | — / — / — / — |
| `WeaponTurretPinhole` | 30000 | 700 | burst 3@2/s cd10 | 191 | 5000 | — / — / — / — |
| `WeaponTurretZicSt40` | 670 | 57 | burst 3@3/s cd0.4 | 160 |  | — / — / — / — |
| `WeaponTurretShard` | 10000 | 400 | 0.4/s | 160 | 1500 | — / — / — / — |
| `WeaponTurretSerpentMissile` | 5000 | 254 | 0.5/s | 127 | 350 | — / — / — / — |
| `WeaponTurretHydra` | 20000 | 414 | burst 3@2/s cd10 | 113 | 4000 | — / — / — / — |
| `WeaponTurretR300` | 15000 | 2014 | 0.05/s | 101 |  | — / — / — / — |
| `WeaponLaserTurretPrometheus` | 17500 | 650 | 0.15/s | 98 | 5000 | — / — / — / — |
| `WeaponTurretFang` | 2000 | 52 | burst 5@5/s cd2 | 93 | 50 | — / — / — / — |
| `WeaponTurretLongbow` | 15000 | 52 | burst 15@11/s cd8 | 84 |  | — / — / — / — |
| `WeaponTurretCyrexaHECluster` | 15000 | 414 | burst 2@2/s cd10 | 79 |  | — / — / — / — |
| `WeaponTurretDravon` | 900 | 52 | 1.5/s | 78 |  | — / — / — / — |
| `WeaponTurretVespera` | 1500 | 84 | burst 13@16/s cd20 | 53 |  | — / — / — / — |
| `WeaponTurretTovek` | 10000 | 151 | 0.2/s | 30 |  | — / — / — / — |
| `WeaponTurretM220` | 3500 | 46 | 0.2/s | 9 | 500 | — / — / — / — |
| `WeaponTurretTarnyx` | 10000 | 121 | 0.066/s | 8 | 150 | — / — / — / — |
| `WeaponTurretTarnyxReload` | 10000 | 121 | 0.066/s | 8 |  | — / — / — / — |
| `WeaponTurretHarbringer` | 1250000 | 106 | 0.04/s | 4 | 4000 | — / — / — / — |
| `WeaponTurretFlare` | 750 | 0 | burst 15@3/s cd15 | 0 |  | — / — / — / — |

---

## 3. Броня мобов (одежда с компонентом `Armor`)

В выборку попало около 830 прототипов с ненулевыми коэффициентами (нижние 500 — рюкзаки/ящики с «пустым» `Armor`, их отбросил).
Распределение: `outerClothing` 486, `HEAD` 289, `belt`/`mask`/прочее — единицы. Всего ~260 различных наборов коэффициентов.
Чем **меньше** коэффициент, тем лучше защита (0.5 = −50 % урона).

### Тиры по среднему коэффициенту (Blunt/Slash/Piercing/Heat) для нагрудной брони

| Тир | Диапазон | Примеры | Скорость |
|---|---|---|---|
| Выбросы (≤0.2) | 0.05–0.2 | `ClothingOuterHardsuitDeathsquad` (0.1, speed 1.0), `Juggernaut` (0.2, 0.9), `Chronolegioneer` (Goobstation, 0.05, 0.7) | 0.7–1.0 |
| Тяжёлая | 0.2–0.45 | Forge: `HV7` (B.35 P.225 H.375), `TSFMCHeavyJuggernaut`, `RI22`, `TSFMCM86`, `RenegateHeavyJuggernaut` | 0.62–0.93 |
| **«Лёгкая, но тяжёлая по защите»** | 0.2–0.35 | `ClothingOuterArmorMKVIVestWeb` (B.3 S.3 P.2 H.2, Shock .2), `ClothingOuterHardsuitSyndieSST` (B.3 P.2 H.2, Rad 0), `SyndieCommander`/`ERTLeader` (B.35 P.27 H.4) | **1.0** |
| Средняя | 0.45–0.6 | Большинство хардсьютов (`Syndie`, `HV2`, `ViperGroup*`, `NexusMilT*`) | 0.75–1.0 |
| Лёгкая | 0.6–0.9 | Бронежилеты, пальто (`ArmorBulletproof` P.4 B.9, `Riot` P.7 B.4, пальто Empire P.45–.8) | 1.0 |
| Без брони | 0.9–1.0 | Рабочие хардсьюты (Engineering/Medical и т.п.), только Rad/Caustic | 0.8–1.1 |

### Шлемы

Шлемы заметно слабее корпуса: типичный хардсьют-шлем 0.9 (131 прототип с 0.9/0.9/0.9/0.9), боевые 0.8–0.85, 0.95 — у 28 шт.
Исключения: `HelmetHardsuitDeathsquad`/`Swat` (0.8) и `Chronolegioneer` (0.1).
Плоские вычеты (`flatReductions`) есть только на части шлемов: Blunt/Piercing/Slash −10 (`Warden`, `SecurityRed`, `HV2`),
−15 (`Cybersun`, `ERTChaplain`, `Juggernaut ReverseEngineered`), −7.5 (HME Heavy), Heat −10 (`SyndieElite`, `CBURN`).

### Заметное по типам урона

- Броня почти везде лучше против **Piercing**, чем против **Heat** (БП-жилет: P 0.4 / H 0.9; `ArmorHeavy`: P 0.5 / H 0.7;
  `ArmorRiot`: P 0.7 / H 0.9). Лазеры (Heat) пробивают её в 1.5–2.5× эффективнее пуль при той же цифре урона.
- Radiation: большинство хардсьютов 0.25–0.5, обычная одежда 1.0. Caustic: 0.1–1.0 разброс.
- `Shock` задан примерно у 67 предметов, `Cold` у 27, `Poison` у 20 — для типов урона из энергетики Левиафанов это почти не покрыто.

---

## 4. Стрелковое оружие (ручное)

Разобрано ~505 прототипов с `Gun` и найденным боеприпасом (мехи, турели, мобы и отладочные исключены из рейтингов).
Урон за выстрел — сумма по всем типам кроме `Structural` (по структурам) × число пеллет.

### Медианы по слоям

| Класс | Слой | Урон/выстрел, медиана | DPS, медиана | DPS, макс |
|---|---|---:|---:|---:|
| Лазер/энергия | vanilla | 24 | 40 | 300 |
| | `_Forge` | 38.5 | 82 | 320 |
| | `_Mono` | 37 | 71 | 234 |
| | `_NF` | 28 | 56 | 160 |
| Кинетика | vanilla | 22.5 | 99 | 480 |
| | `_Forge` | 25 | 86 | 408 |
| | `_Mono` | 28 | **160** | 324 |
| | `_NF` | 23.5 | 97 | 264 |

#### Энергетическое / лазерное (топ-18 по DPS; одинаковые профили схлопнуты)

| Оружие | Слой | Урон за выстрел (по типам) | Пеллеты | Скорострельность | Урон/выстрел | DPS |
|---|---|---|---:|---:|---:|---:|
| `ForgeWeaponEnergyShotgun` | _Forge | Piercing 14, Heat 18 | 5 | 2 | 160 | 320 |
| `WeaponEnergyShotgun` | Entities | Piercing 14, Heat 16 | 5 | 2 | 150 | 300 |
| `WeaponEnergyLMGHeavion` | _Forge | Piercing 14, Heat 24 | 1 | 7.25 | 38 | 275.5 |
| `WeaponEnergyShotgunNexusUdarnik` | _Forge | Piercing 14, Heat 20 | 4 | 2 | 136 | 272 |
| `WeaponRifleADMAutopulserForge` | _Forge | Piercing 14, Heat 20, Radiation 5 | 1 | 6 | 39 | 234 |
| `WeaponEnergyShotgunKiller` | _Forge | Piercing 14, Heat 16 | 5 | 1.5 | 150 | 225.0 |
| `WeaponEnergyShotgunOverseer` | _Mono | Piercing 14, Heat 18 | 5 | 1.35 | 160 | 216.0 |
| `WeaponRifleADMSmgForge` | _Forge | Piercing 14, Heat 20, Radiation 5 | 1 | 5 | 39 | 195 |
| `WeaponEnergyRifleUnion` | _Forge | Piercing 14, Heat 25 | 1 | 5 | 39 | 195 |
| `WeaponLaserTurboNF` | _NF | Heat 20 | 1 | 8 | 20 | 160 |
| `pulse20` | _Forge | Piercing 14, Heat 30 | 1 | 3.5 | 44 | 154.0 |
| `WeaponEnergyRifleNexusKiy` | _Forge | Piercing 14, Heat 26 | 1 | 3.5 | 40 | 140.0 |
| `WeaponLaserCellMG` | _Mono | Heat 14 | 1 | 10 | 14 | 140 |
| `ForgeWeaponEnergyPistolPulse` | _Forge | Piercing 14, Heat 30 | 1 | 2.8 | 44 | 123.2 |

#### Кинетическое (топ-22 по DPS; одинаковые профили схлопнуты)

| Оружие | Слой | Урон за выстрел (по типам) | Пеллеты | Скорострельность | Урон/выстрел | DPS |
|---|---|---|---:|---:|---:|---:|
| `WeaponShotgunImprovisedLoaded` | Entities | Piercing 7, Slash 5 | 10 | 4 | 120 | 480 |
| `WeaponRifleADMMachinegunForge` | _Forge | Piercing 14, Slash 10, Blunt 10 | 1 | 12 | 34 | 408 |
| `WeaponShotgunBigLeadyRegistered` | _Mono | Piercing 27 | 6 | 2 | 162 | 324 |
| `WeaponShotgunHandmade` | Entities | Piercing 11 | 6 | 4 | 66 | 264 |
| `WeaponShotgunSultanPulsar` | _Mono | Piercing 27 | 6 | 1.6 | 162 | 259.2 |
| `WeaponLmgType99` | _Forge | Piercing 32 | 1 | 8 | 32 | 256 |
| `WeaponLightMachineGunL6` | Entities | Piercing 29 | 1 | 8 | 29 | 232 |
| `WeaponShotgunDoubleBarreled` | Entities | Piercing 11 | 6 | 3.5 | 66 | 231.0 |
| `WeaponLMGMR8B` | _Mono | Piercing 45 | 1 | 5 | 45 | 225 |
| `WeaponRifleWSPRTarkhan` | _Mono | Piercing 32 | 1 | 7 | 32 | 224 |
| `WeaponLMGGrizzly` | _Mono | Piercing 28 | 1 | 8 | 28 | 224 |

### Время убийства человека (200 HP, все выстрелы в торс)

| Оружие | Без брони | БП-жилет | Хардсьют HV2 | Тяжёлая броня | Juggernaut |
|---|---:|---:|---:|---:|---:|
| `WeaponRifleWSPR` (P29, 7.5/с) | 0.9 с | 2.3 | 2.5 | 1.8 | 4.6 |
| `WeaponLightMachineGunL6` (P29, 8/с) | 0.9 | 2.2 | 2.3 | 1.7 | 4.3 |
| `WeaponSubMachineGunSakura` (P20, 10/с) | 1.0 | 2.5 | 2.7 | 2.0 | 5.0 |
| `WeaponShotgunBulldog` (6×P11, 3/с) | 1.0 | 2.5 | 2.7 | 2.0 | 5.1 |
| `WeaponEnergyRifleUnion` (P14+H25, 5/с) | 1.0 | 1.4 | 2.2 | 1.6 | 5.1 |
| `WeaponRifleADMAutopulserForge` (P14+H20+R5, 6/с) | 0.9 | 1.2 | 1.9 | 1.3 | 4.3 |
| `WeaponEnergyLMGHeavion` (P14+H24, 7.25/с) | 0.7 | 1.0 | 1.5 | 1.2 | 3.6 |
| `WeaponLaserCarbine` (H28, 3/с, ваниль) | 2.4 | 2.6 | 4.5 | 3.4 | 11.9 |

---

## 5. Выводы по балансу

См. ответ в чате; ключевые тезисы:

1. **Щиты.** Тиры T1–T3 построены с одинаковым временем регена (100 с), поэтому щит T3 (1800/с) недостижим для
   большинства орудий: он «держит» всё, что не даёт ≥ 1800 устойчивого DPS по щиту.
2. **Дешёвые скорострельные пушки — лучший антищитовой инструмент.** `RAC-30 Draupnir` (1000 кр.) даёт ~5500 DPS,
   `AC-35` (3000) ~4200, `L85` (250) ~1320. Дорогие «особые» орудия в этой метрике слабы: `Reaper` (1.5 млн) ~540,
   `Harbringer` (1.25 млн) ~4 (его ценность — ион/ЭМИ, а не урон), `Tartarus` (175 тыс.) ~290.
3. **Выбросы в данных:** `WeaponTurretCharonReload` (fireRate 3 при ёмкости 1) даёт «42 000 DPS» — похоже на ошибку темпа;
   `WeaponTurretCharon` (батарейный) — 700. Майнинг-лазеры `Apollo`/`Flayer` (~2800) бьют щиты сильнее боевых лазеров
   (`Prometheus` ~100).
4. **Броня.** Три прототипа нарушают «защита ↔ скорость»: `ArmorMKVIVestWeb`, `HardsuitSyndieSST`, `HardsuitDeathsquad`
   (≤0.3 при speed 1.0).
5. **Стрелки.** TTK без брони ~1 с у любого рифла, `_Mono` кинетика примерно вдвое быстрее по медиане DPS, чем `_Forge`;
   `_Forge` ADM/Asakim пулемёты (12/с × 34 = 408 DPS) выше любого рифла.
