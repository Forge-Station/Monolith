# Forge-Change: Russian translation of the Wolfgate NPC dialogue and encounter strings.
wf-encounter-name-abductor-light = Корабль похитителей-риверов
wf-encounter-name-abductor-medium = Работорговцы-риверы

wf-bounty-title-abductor-light = Корабль похитителей-риверов
wf-bounty-desc-abductor-light = Экипаж корабля {$ship}, разыскивается за похищения людей. Оплата после гибели экипажа или уничтожения корабля.
wf-bounty-title-abductor-medium = Работорговцы-риверы
wf-bounty-desc-abductor-medium = Экипаж корабля {$ship}, разыскивается за похищения людей. Оплата после гибели экипажа или уничтожения корабля.

# Read out to the whole sector when someone is taken.
wf-encounter-abduct-sender = Диспетчерская служба сектора
wf-encounter-abduct-taken = Похищение: {$name}. Корабль похитителей: {$ship}. Риверы требуют выкуп: {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    }. На корабль выдан ордер.

# Told to the prisoner.
wf-encounter-abduct-prisoner-told = Вас держат ради выкупа. Щёлкните по стулу правой кнопкой, чтобы заплатить: {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    }.
wf-encounter-abduct-prisoner-short = Вам не хватает денег на выкуп: {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    }.
wf-encounter-abduct-released-paid = Оплачено. Риверы возвращают вас на борт.
wf-encounter-abduct-released-free = Риверам надоело ждать, и они отправляют вас обратно.
wf-encounter-abduct-verb-pay = Заплатить выкуп ({$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    })
wf-encounter-abduct-handover-told = Выкуп уплачен. Двери открыты. Кто-то летит состыковаться и забрать вас.

# On the mass scanner, for a ship holding someone.
wf-encounter-abduct-iff-label = ЗАЛОЖНИК НА БОРТУ - {$name}

# Said down the hail to whoever answers aboard the prisoner's ship.
wf-encounter-abduct-demand = {$name} у нас. {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    } — и вернём целым куском.
wf-encounter-abduct-handover = Уплачено. Стыкуйтесь с нами и забирайте своё: {$name}. Никто на борту вас не тронет. У вас {$minutes} мин.
wf-encounter-abduct-short = У вас нет {$ransom} {$ransom ->
        [one] талера
       *[other] талеров
    }. Будут — перезвоните.
wf-encounter-abduct-refused = Дело ваше. Значит, остаётся у нас.
wf-encounter-abduct-option-pay = Заплатить {$ransom} {$ransom ->
        [one] талер
        [few] талера
       *[other] талеров
    }
wf-encounter-abduct-option-refuse = Отказаться

# The admin's encounter window and wf_encounter list.
wf-encounter-abduct-status-close = сближается с {$ship}
wf-encounter-abduct-status-dock = стыкуется с {$ship}
wf-encounter-abduct-status-grab = похищает человека с {$ship}
wf-encounter-abduct-status-ransom = удерживает ради выкупа: {$name}
wf-encounter-abduct-status-handover = оплачено, ждёт, пока заберут пленника
wf-encounter-admin-order-abduct-unreachable = Этот корабль пристыкован к станции или скрыт.
wf-encounter-admin-order-abduct-nobody = На борту этого корабля некого похищать.
