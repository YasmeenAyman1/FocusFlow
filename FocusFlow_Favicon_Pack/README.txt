FocusFlow favicon package

Included:
- favicon.ico (16, 32, 48, 64, 128, 256)
- PNG favicons: 16, 32, 48, 64, 96, 128, 180, 192, 256, 512 px
- apple-touch-icon.png (180x180)
- site.webmanifest (PWA icon references)

For a typical website, copy the files into your public/ folder and add this
inside the HTML <head>:

<link rel="icon" href="/favicon.ico" sizes="any">
<link rel="icon" type="image/png" sizes="32x32" href="/favicon-32x32.png">
<link rel="apple-touch-icon" href="/apple-touch-icon.png">
<link rel="manifest" href="/site.webmanifest">

All exported icon images have transparent backgrounds.
