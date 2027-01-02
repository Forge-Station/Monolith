wg-subtle-verb = Тихий эмоут
wg-subtle-verb-message = Сделать то, что заметят только те, кто стоит вплотную.
wg-subtle-dialog-title = Тихий эмоут
wg-subtle-dialog-prompt = Действие
wg-subtle-cannot-emote = Сейчас вы не можете этого сделать.

wg-subtle-wrap-message = [italic][color=#c9a9d6]{ PROPER($entity) ->
    *[false] { $entityName } { $message }[/color][/italic]
     [true] { CAPITALIZE($entityName) } { $message }[/color][/italic]
    }

## chat channel
hud-chatbox-select-channel-Subtle = Тихо
hud-chatbox-channel-Subtle = Тихий эмоут

## subtle command
cmd-subtle-desc = Совершает действие, которое видят только стоящие вплотную.
cmd-subtle-help = Использование: {$command} <действие>
cmd-subtle-hint = <действие>

## subtle LOOC
wg-sooc-wrap-message = SOOC: [bold]{$entityName}:[/bold] {$message}
wg-sooc-wrap-message-admin = SOOC: [bold]{$entityName} ({$player}):[/bold] {$message}
hud-chatbox-select-channel-SubtleOOC = SOOC
hud-chatbox-channel-SubtleOOC = SOOC
cmd-sooc-desc = Отправляет LOOC, который видят только стоящие вплотную и администраторы.
cmd-sooc-help = Использование: {$command} <сообщение>
cmd-sooc-hint = <сообщение>
