wf-planet-signals-tag = { $vessels } { $vessels ->
        [one] корабль
       *[other] корабли
    }, { $sites } { $sites ->
        [one] объект
       *[other] объекты
    }, { $people } { $people ->
        [one] человек
       *[other] люди
    }
wf-planet-signals-tag-expedition = Ваша экспедиция здесь
wf-planet-signals-tag-depot = {$depot}: причаливает
wf-planet-signals-title = Сигналы от { $planet }
wf-planet-signals-expedition = Ваша экспедиция: { $site } в { $x }, { $y }
wf-planet-signals-vessels = Корабли
wf-planet-signals-sites = Объекты
wf-planet-signals-none = Ничто на этом мире не излучает сигнал.
wf-planet-signals-unknown-vessel = Неизвестное судно
wf-planet-signals-vessel = { $name }, { $layer }, в { $x }, { $y }
wf-planet-signals-site = { $name } в { $x }, { $y }
wf-planet-signals-site-claimed = { $name } в { $x }, { $y }, экспедиция в пути
wf-planet-signals-layer-ground = на земле
wf-planet-signals-layer-air = в полёте
wf-planet-signals-layer-orbit = на орбите
wf-planet-signals-marker-vessel = { $name }, { $layer }
wf-planet-signals-marker-expedition = Экспедиция: { $site }
wf-planet-signals-marker-distance = Экспедиция { $distance } метров
wf-planet-signals-people = { $count } { $count ->
        [one] человек
       *[other] люди
    } в этом мире. Наименовать можно только тех, кто имеет медицинский трекер.
wf-planet-signals-tracked = Медицинские трекеры
wf-planet-signals-person = { $name }, { $condition }, { $layer }, в { $x }, { $y }
wf-planet-signals-marker-person = { $name } ({ $condition })
wf-planet-signals-condition-alive = живой
wf-planet-signals-condition-critical = критический
wf-planet-signals-condition-dead = мёртвый
wf-planet-signals-layer-underground = под землёй
