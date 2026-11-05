# FilePort

FilePort is a separate Windows C# file manager for Prism projects. Browse
folders, create and organize files, and edit `.prism` and `.toml` documents.
Use **Open Prism IDE** to load the currently open `.prism` file in the Prism
IDE.

## Build

Install the .NET 10 SDK, then run `build-fileport.bat`. The self-contained
single-file executable is written to `publish\win-x64\FilePort.exe`.

Keep the executable in or below the Prism project folder so it can locate
`Prism\prism_ide.py`. FilePort also needs Python 3 with Tkinter available on
PATH to start the IDE.

## File manager

- **Set File opening** registers FilePort as an app for `.prism` files for
  your Windows account.
- **Open Prism File** selects a `.prism` source file and opens it in FilePort's
  editor.
- **Open Prism IDE** starts disabled; it becomes available when a `.prism`
  file is open in the editor. FilePort saves changes before opening that file
  in the IDE.
- Browse using the address bar, **Up**, or double-clicked folders.
- Double-click `.prism` and `.toml` files to edit them. Other files open with
  their registered Windows app.
- The editor uses a dark background with white, larger text. Opening a document
  focuses the editor so typing starts there.
- Enter preserves the current indentation and adds five spaces after Prism
  function and class declarations. Tab and Shift+Tab indent and outdent by five
  spaces; typing `}` at the start of an indented line closes a class block.
- Create folders and Prism/TOML files, rename items with F2, and delete items
  with Delete. Deleting a folder asks for confirmation and removes its
  contents.
- Use Ctrl+S to save. FilePort prompts before discarding unsaved changes.

## Open `.prism` files with FilePort

Run FilePort and select **Set File opening**, or launch:

```bat
FilePort.exe --register
```

This registers FilePort for the current Windows user without administrator
access. Windows may require choosing FilePort in **Settings > Apps > Default
apps** before double-clicking `.prism` files uses it. Launching a file directly
opens it in FilePort:

```bat
FilePort.exe "C:\Projects\game.prism"
```
