if [ ! -d "../MinLang" ]; then
    echo "You need to clone the repo MinLang into ../MinLang"
    exit 1
fi

mkdir -p bundle

dotnet publish -c Release typer.csproj -o bundle

dotnet publish -c Release ../MinLang/Compiler.csproj -o bundle

cp run/run.sh bundle/
cp run/run.ps1 bundle/
cp config.lib.env bundle/
cp -r libs/ bundle/
cp -r libmc/ bundle/