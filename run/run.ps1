param (
    [string]$s = "",
    [string]$m = ""
)

if ($args.Length -lt 2) {
    Write-Host "Usage: $0 <project-main-ucl-file> <coordinates-eg: -3,30,-1> [s=SeriaLang additional args] [-m=MinLang additional args]"
}
else {
    $PROJECT_FILE = $args[0]
    $PROJECT_DIR = Split-Path -Parent $PROJECT_FILE
    $COORDINATES = $args[1]

    ./typer "$PROJECT_FILE" "$PROJECT_DIR/main" -c+=no-progress -c+=error-printstack -Istdlib -Imclib "-I$PROJECT_DIR" $s #  -c+=verbose

    if ($LASTEXITCODE -ne 0) {
        Write-Host "Serialization failed with exit code $LASTEXITCODE"
    }
    else {
        New-Item -ItemType Directory -Force -Path "$PROJECT_DIR/bin" | Out-Null

        ./Compiler $PROJECT_DIR/main.ucobject $PROJECT_DIR/bin/main "$COORDINATES" $m # -O+dbg
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Compiler failed with exit code $LASTEXITCODE"
        }
        else {
            Write-Host "Code compiled to $PROJECT_DIR/bin/main"
        }
    }
}
