# Strings for the Wolfgate custom marking editor (Content.Client/_WF/CustomMarkings). The port brought the code
# without its locale, so the keys showed up raw; these are written fresh.

## Character creator tab
wf-custom-marking-creator-button = Custom markings ({$worn} worn)
wf-custom-marking-creator-hint = Draw your own markings and wear them on top of the standard ones.
wf-custom-marking-default-name = Untitled marking
wf-custom-marking-tile-tooltip = {$name}
    Drawn: {$placement}

## Library window
wf-custom-marking-library-title = Custom marking library
wf-custom-marking-library-heading = Your markings
wf-custom-marking-library-hint = Markings you drew are saved on the server. Pick which ones your character wears.
wf-custom-marking-library-new = New marking
wf-custom-marking-library-import = Import
wf-custom-marking-library-import-tooltip = Load a marking from a PNG file
wf-custom-marking-library-counts = Saved: {$saved}/{$limit}. Worn: {$worn}/{$max}.
wf-custom-marking-library-loading = Loading your markings...
wf-custom-marking-library-empty = You have no custom markings yet. Press "New marking" to draw one.
wf-custom-marking-library-wear = Wear
wf-custom-marking-library-take-off = Take off
wf-custom-marking-library-edit = Edit
wf-custom-marking-library-export = Export to a PNG file
wf-custom-marking-library-delete = Delete
wf-custom-marking-library-delete-confirm = Delete for good?
wf-custom-marking-library-keep = Keep
wf-custom-marking-library-keep-tooltip = Save this marking to your library so it stays after you take it off
wf-custom-marking-library-stray = Not in your library
wf-custom-marking-exported = Saved to {$file}

## Editor window
wf-custom-marking-editor-title-new = New custom marking
wf-custom-marking-editor-title-edit = Edit custom marking
wf-custom-marking-editor-name = Name
wf-custom-marking-editor-placement = Drawn
wf-custom-marking-editor-save = Save
wf-custom-marking-editor-cancel = Cancel
wf-custom-marking-editor-saving = Saving...
wf-custom-marking-editor-reach = The art may reach {$margin} pixels past the edge of the body.
wf-custom-marking-editor-erase-too-much = Too much is erased. At least {$percent}% of the body must stay.

wf-custom-marking-tool-pencil = Pencil
wf-custom-marking-tool-eraser = Eraser
wf-custom-marking-tool-fill = Fill
wf-custom-marking-tool-picker = Pick a colour from the art
wf-custom-marking-tool-bodyeraser = Erase the body under the art
wf-custom-marking-editor-symmetry = Draw symmetrically
wf-custom-marking-editor-undo = Undo
wf-custom-marking-editor-redo = Redo
wf-custom-marking-editor-mirror = Mirror the left half onto the right
wf-custom-marking-editor-flip = Flip this facing horizontally
wf-custom-marking-editor-clear = Clear this facing

wf-custom-marking-editor-nudge-left = Move left
wf-custom-marking-editor-nudge-right = Move right
wf-custom-marking-editor-nudge-up = Move up
wf-custom-marking-editor-nudge-down = Move down

wf-custom-marking-facing-south = Front
wf-custom-marking-facing-north = Back
wf-custom-marking-facing-east = Right
wf-custom-marking-facing-west = Left
wf-custom-marking-editor-facings = Facings

wf-custom-marking-placement-behind = Behind the body
wf-custom-marking-placement-behind-hint = Drawn behind the whole body: tails, wings and anything seen past its edges.
wf-custom-marking-placement-skin = On the skin
wf-custom-marking-placement-skin-hint = Drawn on the body, under underwear and clothing.
wf-custom-marking-placement-hands = On the hands
wf-custom-marking-placement-hands-hint = Drawn over hands and feet, above the uniform but under gloves and shoes.
wf-custom-marking-placement-hair = Over the hair
wf-custom-marking-placement-hair-hint = Drawn over the hair, under hats and masks.
wf-custom-marking-placement-front = Over clothing
wf-custom-marking-placement-front-hint = Drawn over everything the character wears.
wf-custom-marking-placement-facehappy = Face: happy
wf-custom-marking-placement-facehappy-hint = Shown on a Protogen's visor in place of the normal face while it is happy. Doesn't count against the limit.
wf-custom-marking-placement-facesad = Face: sad
wf-custom-marking-placement-facesad-hint = Shown on a Protogen's visor in place of the normal face while it is sad. Doesn't count against the limit.
wf-custom-marking-placement-faceangry = Face: angry
wf-custom-marking-placement-faceangry-hint = Shown on a Protogen's visor in place of the normal face while it is angry. Doesn't count against the limit.
wf-custom-marking-placement-facealert = Face: alert
wf-custom-marking-placement-facealert-hint = Shown on a Protogen's visor in place of the normal face while it is alert. Doesn't count against the limit.
wf-custom-marking-placement-facelove = Face: in love
wf-custom-marking-placement-facelove-hint = Shown on a Protogen's visor in place of the normal face while it is in love. Doesn't count against the limit.
wf-custom-marking-placement-faceglitch = Face: glitch
wf-custom-marking-placement-faceglitch-hint = Shown on a Protogen's visor in place of the normal face while it is glitching or overheated. Doesn't count against the limit.
wf-custom-marking-placement-facetalk = Face: speaking
wf-custom-marking-placement-facetalk-hint = An open mouth, shown by turns with the normal face while the Protogen speaks. Doesn't count against the limit.

## Animation
wf-custom-marking-editor-frames = Frames
wf-custom-marking-editor-frame-count = Frame {$frame} of {$frames}
wf-custom-marking-editor-frame-previous = Previous frame
wf-custom-marking-editor-frame-next = Next frame
wf-custom-marking-editor-frame-add = Add a frame
wf-custom-marking-editor-frame-remove = Remove this frame
wf-custom-marking-editor-frame-play = Play the animation
wf-custom-marking-editor-frame-move-left = Move the frame earlier
wf-custom-marking-editor-frame-move-right = Move the frame later
wf-custom-marking-editor-frame-reverse = Reverse the frame order
wf-custom-marking-editor-frame-time-all = Use this frame time for every frame
wf-custom-marking-editor-frame-ping-pong = Play forwards, then backwards
wf-custom-marking-editor-frame-time = Frame time
wf-custom-marking-editor-frame-time-tooltip = How long this frame is shown, in seconds ({$min} to {$max})
wf-custom-marking-editor-onion-skin = Onion skin
wf-custom-marking-editor-onion-skin-tooltip = Show the neighbouring frames faintly behind this one

## Preview options
wf-custom-marking-editor-show-body = Body
wf-custom-marking-editor-show-clothes = Clothes
wf-custom-marking-editor-show-grid = Grid
wf-custom-marking-editor-show-hair = Hair
wf-custom-marking-editor-show-hair-tooltip = Show your hair under the art
wf-custom-marking-editor-colour-skin = Skin colour
wf-custom-marking-editor-colour-hair = Hair colour
wf-custom-marking-editor-colour-facial-hair = Facial hair colour
wf-custom-marking-editor-colour-eyes = Eye colour
wf-custom-marking-editor-opacity = Opacity
wf-custom-marking-editor-opacity-tooltip = How solid the colour you draw with is

## Closing the editor
wf-custom-marking-close-title = Unsaved marking
wf-custom-marking-close-text = You have unsaved changes. Save the marking before closing?
wf-custom-marking-close-save = Save
wf-custom-marking-close-discard = Discard
wf-custom-marking-close-keep = Keep editing

## Errors
wf-custom-marking-error-blank = The marking is empty. Draw something first.
wf-custom-marking-error-failed = Could not save the marking. Try again later.
wf-custom-marking-error-import = Could not read that file. Use a PNG image.
wf-custom-marking-error-export = Could not write the file.
wf-custom-marking-error-disabled = Custom markings are turned off on this server.
wf-custom-marking-error-cooldown = You are saving too fast. Wait a little and try again.
wf-custom-marking-error-invalid = The marking is not valid.
wf-custom-marking-error-missing = That marking no longer exists.
wf-custom-marking-error-full = Your library is full. Delete a marking first.
wf-custom-marking-error-blocked = You are not allowed to upload custom markings.
wf-custom-marking-error-daily = You reached the daily limit of new markings. Try again tomorrow.

## Admin verbs
wf-custom-marking-admin-remove = Remove custom markings
wf-custom-marking-admin-block = Remove custom markings and block the uploader
