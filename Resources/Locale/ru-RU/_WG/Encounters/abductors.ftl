# Forge-Change: Russian translation of the Wolfgate NPC dialogue and encounter strings.
wg-encounter-name-abductor-light = Корабль похитителей-риверов
wg-encounter-name-abductor-medium = Работорговцы-риверы

wg-bounty-title-abductor-light = Корабль похитителей-риверов
wg-bounty-desc-abductor-light = Экипаж корабля {$ship}, разыскивается за похищения людей. Оплата после гибели экипажа или уничтожения корабля.
wg-bounty-title-abductor-medium = Работорговцы-риверы
wg-bounty-desc-abductor-medium = Экипаж корабля {$ship}, разыскивается за похищения людей. Оплата после гибели экипажа или уничтожения корабля.

# Read out to the whole sector when someone is taken.
wg-encounter-abduct-sender = Диспетчерская служба сектора
wg-encounter-abduct-taken = Похищение: {$name}. Корабль похитителей: {$ship}. Риверы требуют выкуп: {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    }. На корабль выдан ордер.

# Told to the prisoner.
wg-encounter-abduct-prisoner-told = Вас держат ради выкупа. Щёлкните по стулу правой кнопкой, чтобы заплатить: {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    }.
wg-encounter-abduct-prisoner-short = Вам не хватает денег на выкуп: {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    }.
wg-encounter-abduct-released-paid = Оплачено. Риверы возвращают вас на борт.
wg-encounter-abduct-released-free = Риверам надоело ждать, и они отправляют вас обратно.
wg-encounter-abduct-verb-pay = Заплатить выкуп ({$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    })
wg-encounter-abduct-handover-told = Выкуп уплачен. Двери открыты. Кто-то летит состыковаться и забрать вас.

# On the mass scanner, for a ship holding someone.
wg-encounter-abduct-iff-label = ЗАЛОЖНИК НА БОРТУ - {$name}

# Said down the hail to whoever answers aboard the prisoner's ship.
wg-encounter-abduct-demand = {$name} у нас. {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    } — и вернём целым куском.
wg-encounter-abduct-handover = Уплачено. Стыкуйтесь с нами и забирайте своё: {$name}. Никто на борту вас не тронет. У вас {$minutes} мин.
wg-encounter-abduct-short = У вас нет {$ransom} {$ransom ->
        [one] талера
       *[other] талеров
    }. Будут — перезвоните.
wg-encounter-abduct-refused = Дело ваше. Значит, остаётся у нас.
wg-encounter-abduct-option-pay = Заплатить {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    }
wg-encounter-abduct-option-refuse = Отказаться

# The admin's encounter window and wg_encounter list.
wg-encounter-abduct-status-close = сближается с {$ship}
wg-encounter-abduct-status-dock = стыкуется с {$ship}
wg-encounter-abduct-status-grab = похищает человека с {$ship}
wg-encounter-abduct-status-ransom = удерживает ради выкупа: {$name}
wg-encounter-abduct-status-handover = оплачено, ждёт, пока заберут пленника
wg-encounter-admin-order-abduct-unreachable = Этот корабль пристыкован к станции или скрыт.
wg-encounter-admin-order-abduct-nobody = На борту этого корабля некого похищать.
