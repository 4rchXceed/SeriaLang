if [ "$#" -lt 2 ]; then
    echo "Usage: $0 <project-main-ucl-file> <coordinates-eg: -3,30,-1>"
    exit 1
fi

PROJECT_FILE="$1"
PROJECT_DIR=$(dirname "$PROJECT_FILE")
COORDINATES="$2"
ADDITIONAL_ARGS_S=""
ADDITIONAL_ARGS_M=""
while getopts 'abc:h' opt; do
    case "$opt" in
        s)
            arg="$OPTARG"
            ADDITIONAL_ARGS_S="$arg"
            ;;
        m)
            arg="$OPTARG"
            ADDITIONAL_ARGS_M="$arg"
            ;;
        ?|h)
            ;;
    esac
done

# dotnet run --project typer.csproj $PROJECT_FILE/main.ucl $PROJECT_FILE/main -c+=no-progress -c+=error-printstack -Istdlib -Imclib -I$PROJECT_FILE #  -c+=verbose

./typer "$PROJECT_FILE" "$PROJECT_DIR/main" -c+=no-progress -c+=error-printstack -Istdlib -Imclib "-I$PROJECT_DIR" $ADDITIONAL_ARGS_S #  -c+=verbose

if [ $? -ne 0 ]; then
    echo "Serialization failed."
    exit 1
fi

mkdir -p $PROJECT_DIR/bin

./Compiler "$PROJECT_DIR/main.ucobject" "$PROJECT_DIR/bin/main" "$COORDINATES" $ADDITIONAL_ARGS_M # -O+dbg

if [ $? -ne 0 ]; then
    echo "MC Compilation failed."
    exit 1
fi

echo "Code compiled to $PROJECT_DIR/bin/main"

# dotnet run --project ../MinLang/Compiler/Compiler.csproj $PROJECT_FILE/main.ucobject $PROJECT_FILE/bin/main "$COORDINATES" # -O+dbg
