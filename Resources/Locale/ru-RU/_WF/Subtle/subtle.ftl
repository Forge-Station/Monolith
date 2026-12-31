wf-subtle-verb = Тихий эмоут
wf-subtle-verb-message = Сделать то, что заметят только те, кто стоит вплотную.
wf-subtle-dialog-title = Тихий эмоут
wf-subtle-dialog-prompt = Действие
wf-subtle-cannot-emote = Сейчас вы не можете этого сделать.

wf-subtle-wrap-message = [italic][color=#c9a9d6]{ PROPER($entity) ->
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
wf-sooc-wrap-message = SOOC: [bold]{$entityName}:[/bold] {$message}
wf-sooc-wrap-message-admin = SOOC: [bold]{$entityName} ({$player}):[/bold] {$message}
hud-chatbox-select-channel-SubtleOOC = SOOC
hud-chatbox-channel-SubtleOOC = SOOC
cmd-sooc-desc = Отправляет LOOC, который видят только стоящие вплотную и администраторы.
cmd-sooc-help = Использование: {$command} <сообщение>
cmd-sooc-hint = <сообщение>
