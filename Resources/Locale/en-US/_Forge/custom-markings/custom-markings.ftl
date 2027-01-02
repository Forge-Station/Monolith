# Strings for the Wolfgate custom marking editor (Content.Client/_WG/CustomMarkings). The port brought the code
# without its locale, so the keys showed up raw; these are written fresh.

## Character creator tab
wg-custom-marking-creator-button = Custom markings ({$worn} worn)
wg-custom-marking-creator-hint = Draw your own markings and wear them on top of the standard ones.
wg-custom-marking-default-name = Untitled marking
wg-custom-marking-tile-tooltip = {$name}
    Drawn: {$placement}

## Library window
wg-custom-marking-library-title = Custom marking library
wg-custom-marking-library-heading = Your markings
wg-custom-marking-library-hint = Markings you drew are saved on the server. Pick which ones your character wears.
wg-custom-marking-library-new = New marking
wg-custom-marking-library-import = Import
wg-custom-marking-library-import-tooltip = Load a marking from a PNG file
wg-custom-marking-library-counts = Saved: {$saved}/{$limit}. Worn: {$worn}/{$max}.
wg-custom-marking-library-loading = Loading your markings...
wg-custom-marking-library-empty = You have no custom markings yet. Press "New marking" to draw one.
wg-custom-marking-library-wear = Wear
wg-custom-marking-library-take-off = Take off
wg-custom-marking-library-edit = Edit
wg-custom-marking-library-export = Export to a PNG file
wg-custom-marking-library-delete = Delete
wg-custom-marking-library-delete-confirm = Delete for good?
wg-custom-marking-library-keep = Keep
wg-custom-marking-library-keep-tooltip = Save this marking to your library so it stays after you take it off
wg-custom-marking-library-stray = Not in your library
wg-custom-marking-exported = Saved to {$file}

## Editor window
wg-custom-marking-editor-title-new = New custom marking
wg-custom-marking-editor-title-edit = Edit custom marking
wg-custom-marking-editor-name = Name
wg-custom-marking-editor-placement = Drawn
wg-custom-marking-editor-save = Save
wg-custom-marking-editor-cancel = Cancel
wg-custom-marking-editor-saving = Saving...
wg-custom-marking-editor-reach = The art may reach {$margin} pixels past the edge of the body.
wg-custom-marking-editor-erase-too-much = Too much is erased. At least {$percent}% of the body must stay.

wg-custom-marking-tool-pencil = Pencil
wg-custom-marking-tool-eraser = Eraser
wg-custom-marking-tool-fill = Fill
wg-custom-marking-tool-picker = Pick a colour from the art
wg-custom-marking-tool-bodyeraser = Erase the body under the art
wg-custom-marking-editor-symmetry = Draw symmetrically
wg-custom-marking-editor-undo = Undo
wg-custom-marking-editor-redo = Redo
wg-custom-marking-editor-mirror = Mirror the left half onto the right
wg-custom-marking-editor-flip = Flip this facing horizontally
wg-custom-marking-editor-clear = Clear this facing

wg-custom-marking-editor-nudge-left = Move left
wg-custom-marking-editor-nudge-right = Move right
wg-custom-marking-editor-nudge-up = Move up
wg-custom-marking-editor-nudge-down = Move down

wg-custom-marking-facing-south = Front
wg-custom-marking-facing-north = Back
wg-custom-marking-facing-east = Right
wg-custom-marking-facing-west = Left
wg-custom-marking-editor-facings = Facings

wg-custom-marking-placement-behind = Behind the body
wg-custom-marking-placement-behind-hint = Drawn behind the whole body: tails, wings and anything seen past its edges.
wg-custom-marking-placement-skin = On the skin
wg-custom-marking-placement-skin-hint = Drawn on the body, under underwear and clothing.
wg-custom-marking-placement-hands = On the hands
wg-custom-marking-placement-hands-hint = Drawn over hands and feet, above the uniform but under gloves and shoes.
wg-custom-marking-placement-hair = Over the hair
wg-custom-marking-placement-hair-hint = Drawn over the hair, under hats and masks.
wg-custom-marking-placement-front = Over clothing
wg-custom-marking-placement-front-hint = Drawn over everything the character wears.
wg-custom-marking-placement-facehappy = Face: happy
wg-custom-marking-placement-facehappy-hint = Shown on a Protogen's visor in place of the normal face while it is happy. Doesn't count against the limit.
wg-custom-marking-placement-facesad = Face: sad
wg-custom-marking-placement-facesad-hint = Shown on a Protogen's visor in place of the normal face while it is sad. Doesn't count against the limit.
wg-custom-marking-placement-faceangry = Face: angry
wg-custom-marking-placement-faceangry-hint = Shown on a Protogen's visor in place of the normal face while it is angry. Doesn't count against the limit.
wg-custom-marking-placement-facealert = Face: alert
wg-custom-marking-placement-facealert-hint = Shown on a Protogen's visor in place of the normal face while it is alert. Doesn't count against the limit.
wg-custom-marking-placement-facelove = Face: in love
wg-custom-marking-placement-facelove-hint = Shown on a Protogen's visor in place of the normal face while it is in love. Doesn't count against the limit.
wg-custom-marking-placement-faceglitch = Face: glitch
wg-custom-marking-placement-faceglitch-hint = Shown on a Protogen's visor in place of the normal face while it is glitching or overheated. Doesn't count against the limit.
wg-custom-marking-placement-facetalk = Face: speaking
wg-custom-marking-placement-facetalk-hint = An open mouth, shown by turns with the normal face while the Protogen speaks. Doesn't count against the limit.

## Animation
wg-custom-marking-editor-frames = Frames
wg-custom-marking-editor-frame-count = Frame {$frame} of {$frames}
wg-custom-marking-editor-frame-previous = Previous frame
wg-custom-marking-editor-frame-next = Next frame
wg-custom-marking-editor-frame-add = Add a frame
wg-custom-marking-editor-frame-remove = Remove this frame
wg-custom-marking-editor-frame-play = Play the animation
wg-custom-marking-editor-frame-move-left = Move the frame earlier
wg-custom-marking-editor-frame-move-right = Move the frame later
wg-custom-marking-editor-frame-reverse = Reverse the frame order
wg-custom-marking-editor-frame-time-all = Use this frame time for every frame
wg-custom-marking-editor-frame-ping-pong = Play forwards, then backwards
wg-custom-marking-editor-frame-time = Frame time
wg-custom-marking-editor-frame-time-tooltip = How long this frame is shown, in seconds ({$min} to {$max})
wg-custom-marking-editor-onion-skin = Onion skin
wg-custom-marking-editor-onion-skin-tooltip = Show the neighbouring frames faintly behind this one

## Preview options
wg-custom-marking-editor-show-body = Body
wg-custom-marking-editor-show-clothes = Clothes
wg-custom-marking-editor-show-grid = Grid
wg-custom-marking-editor-show-hair = Hair
wg-custom-marking-editor-show-hair-tooltip = Show your hair under the art
wg-custom-marking-editor-colour-skin = Skin colour
wg-custom-marking-editor-colour-hair = Hair colour
wg-custom-marking-editor-colour-facial-hair = Facial hair colour
wg-custom-marking-editor-colour-eyes = Eye colour
wg-custom-marking-editor-opacity = Opacity
wg-custom-marking-editor-opacity-tooltip = How solid the colour you draw with is

## Closing the editor
wg-custom-marking-close-title = Unsaved marking
wg-custom-marking-close-text = You have unsaved changes. Save the marking before closing?
wg-custom-marking-close-save = Save
wg-custom-marking-close-discard = Discard
wg-custom-marking-close-keep = Keep editing

## Errors
wg-custom-marking-error-blank = The marking is empty. Draw something first.
wg-custom-marking-error-failed = Could not save the marking. Try again later.
wg-custom-marking-error-import = Could not read that file. Use a PNG image.
wg-custom-marking-error-export = Could not write the file.
wg-custom-marking-error-disabled = Custom markings are turned off on this server.
wg-custom-marking-error-cooldown = You are saving too fast. Wait a little and try again.
wg-custom-marking-error-invalid = The marking is not valid.
wg-custom-marking-error-missing = That marking no longer exists.
wg-custom-marking-error-full = Your library is full. Delete a marking first.
wg-custom-marking-error-blocked = You are not allowed to upload custom markings.
wg-custom-marking-error-daily = You reached the daily limit of new markings. Try again tomorrow.

## Admin verbs
wg-custom-marking-admin-remove = Remove custom markings
wg-custom-marking-admin-block = Remove custom markings and block the uploader
