# Корабельная громкая связь, тревоги и сообщения.
ship-alert-code-green = Зелёный код

ship-alert-code-green-desc = Штатная работа. Известных угроз нет.

ship-alert-code-green-announcement = Внимание экипажу, зелёный код. Возобновить штатную работу.

ship-alert-code-yellow = Жёлтый код

ship-alert-code-yellow-desc = Повышенная готовность. Ожидайте приказов.

ship-alert-code-yellow-announcement = Внимание экипажу, жёлтый код. Закрепите оборудование и ожидайте у своих постов.

ship-alert-code-red = Красный код

ship-alert-code-red-desc = Ведутся боевые действия. Боевая тревога.

ship-alert-code-red-announcement =
    Внимание экипажу, красный код. Боевая тревога. Обеспечить безопасность
    всех отсеков. Это не учения.

ship-alert-code-black = Чёрный код

ship-alert-code-black-desc = Корабль на грани гибели. Покиньте корабль.

ship-alert-code-black-announcement =
    Внимание экипажу, покинуть корабль. Направляйтесь к ближайшей
    спасательной капсуле или стыковочному порту. Это не учения.

ship-pa-general-quarters-announcement = Боевая тревога! Всему экипажу занять боевые посты.

ship-pa-general-quarters-secure = Отбой боевой тревоги. Экипажу вернуться к обычным обязанностям.

ship-pa-sender = { $ship }: громкая связь

ship-pa-unknown-ship = Неизвестное судно

ship-pa-bubble = [BubbleHeader][bold]{$sender}[/bold][/BubbleHeader] [BubbleContent][color={$color}]{$message}[/color][/BubbleContent]

ship-pa-announce-cooldown = Система громкой связи ещё занята. Подождите перед следующим объявлением.

ship-pa-announce-no-speakers = На борту нет работающих громкоговорителей.

ship-pa-sound-disabled = Воспроизведение внешних аудиозаписей отключено.

ship-pa-sound-cooldown =
    { $seconds ->
        [one] Подождите { $seconds } секунду перед запросом следующей записи.
        [few] Подождите { $seconds } секунды перед запросом следующей записи.
       *[many] Подождите { $seconds } секунд перед запросом следующей записи.
    }

ship-pa-sound-refused = Система громкой связи не может воспроизвести эту запись.

ship-pa-sound-queued = Запись загружается. Воспроизведение начнётся у каждого слушателя по мере получения.

ship-pa-playlist-added = Добавлено в очередь под номером { $position }.

ship-pa-playlist-full = Очередь заполнена. Дождитесь окончания записи или удалите одну из очереди.

ship-pa-subtitle-title = { $ship } · Громкая связь
