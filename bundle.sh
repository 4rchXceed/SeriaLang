# YesNo util
# Source - https://stackoverflow.com/a/29436423
# Posted by Tiago Lopo, modified by community. See post 'Timeline' for change history
# Retrieved 2026-06-25, License - CC BY-SA 3.0

function yes_or_no {
    while true; do
        read -p "$* [y/n]: " yn
        case $yn in
            [Yy]*) return 0  ;;
            [Nn]*) echo "Aborted" ; return  1 ;;
        esac
    done
}

# Purge old bundles
if [ -d bundle/ ]; then
    echo "Bundle already present"
    yes_or_no "Remove it?" && rm -r bundle/
fi

# My script:
MINLANG_PATH="../Deps/MinLang"
MINLANG_DOCS_PATH="../Deps/MinLang-docs"

if [ ! -d $MINLANG_PATH ]; then
    echo "You need to clone the repo MinLang into $MINLANG_PATH"
    yes_or_no "Auto-clone it to /tmp?" && rm -rf /tmp/MinLang && git clone https://github.com/4rchXceed/MinLang /tmp/MinLang
    if [ ! -d /tmp/MinLang ]; then
        exit 1
    else
        MINLANG_PATH="/tmp/MinLang"
    fi
fi

if [ ! -d $MINLANG_DOCS_PATH ]; then
    echo "You need to clone the repo MinLang-docs into $MINLANG_DOCS_PATH"
    yes_or_no "Auto-clone it to /tmp?" && rm -rf /tmp/MinLang-docs && git clone https://github.com/4rchXceed/MinLang-docs /tmp/MinLang-docs
    if [ ! -d /tmp/MinLang-docs ]; then
        exit 1
    else
        MINLANG_DOCS_PATH="/tmp/MinLang-docs"
    fi
fi

mkdir -p bundle

echo "Compiling the scripts..."

dotnet publish -c Release typer.csproj -o bundle

dotnet publish -c Release $MINLANG_PATH/Compiler.csproj -o bundle


echo "Updating docs"
if ! [ -x "$(command -v python3)" ]; then
    echo "Python3 not detected"
    if [ -x $(command -v nix-shell) ]; then
        echo "Detected NixOS... Entering a shell with python3..."
        nix-shell -p python3 --run "python3 autodoc/auto_doc.py libmc $MINLANG_DOCS_PATH/docs/MinLang/Libraries/libmc.md LibMC && python3 autodoc/auto_doc.py libs/stdlib $MINLANG_DOCS_PATH/docs/MinLang/Libraries/stdlib.md 'Standard Library'"
    else
        RED='\033[0;31m'
        NC='\033[0m' # No Color
        echo -e "${RED}Skipping docs generation${NC}"
    fi
else
    python3 autodoc/auto_doc.py libmc $MINLANG_DOCS_PATH/docs/MinLang/Libraries/libmc.md LibMC
    python3 autodoc/auto_doc.py libs/stdlib $MINLANG_DOCS_PATH/docs/MinLang/Libraries/stdlib.md "Standard Library"
fi

echo "Copying utils..."

cp run/run.sh bundle/
cp run/run.ps1 bundle/
cp config.lib.env bundle/
cp -r libs/ bundle/
cp -r libmc/ bundle/
cp -r $MINLANG_DOCS_PATH/docs bundle/ # Only include the .md files
cp -r $MINLANG_PATH/ZedLanguageSupport/ bundle/
cp $MINLANG_PATH/README.md bundle/
cp -r autodoc bundle/

echo "Bundle done!"
