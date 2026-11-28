# Profile cropper and storefront menus

Choosing a photo opens a local native dialog with circular preview, pan/drag (mouse/touch or arrow keys), zoom and reset. Cancel does not upload or alter the saved photo. Crop & save outputs 384×384 PNG through the existing authenticated private avatar endpoint. Existing size/format validation remains.

Account disclosure opens on desktop hover and by tap/keyboard; guest and authenticated actions differ. Customer profile photo is fetched only through the authenticated avatar route. Categories with real children display a menu, including nested category links. No fake categories, order counts, or customer data. Current responsive header retained; category navigation wraps to prevent clipping its popup. Escape/outside click closes disclosures. Browser visual and interaction testing still required. No schema migration or external cropper dependency.
