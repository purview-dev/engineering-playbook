set quiet

export TESTINGPLATFORM_EXITCODE_IGNORE := "8"
export DOTNET_CLI_TELEMETRY_OPTOUT := "1"
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE := "1"
export DO_NOT_TRACK := "1"

root_folder := "./src/"
solution_file := root_folder + "EngineeringPlaybook.slnx"
test_solution := solution_file
build_configuration := "Debug"

pipeline_tool := "dotnet purview-build"

# Displays the list of available commands

[private]
default:
    just --list

# Restore the repository's .NET local tools (.config/dotnet-tools.json)
[private]
ensure-pipeline-tool:
    dotnet tool restore

# Run the PR pipeline (restore, build, lint, tests)
[group('Pipeline')]
pipeline-pr *args:
    just ensure-pipeline-tool
    echo "Running PR pipeline..."
    {{ pipeline_tool }} {{ args }}

# Run the build pipeline (restore, build, lint)
[group('Pipeline')]
pipeline-build *args:
    just ensure-pipeline-tool
    echo "Running build pipeline..."
    {{ pipeline_tool }} --Build:RunTests=false --Release:Mode=None {{ args }}

# Run the pipeline with tests enabled
[group('Pipeline')]
pipeline-tests *args:
    just ensure-pipeline-tool
    echo "Running tests pipeline..."
    {{ pipeline_tool }} --Build:RunTests=true --Release:Mode=None {{ args }}

# -----------------------------------------------------------------------------
# Build and Test
# -----------------------------------------------------------------------------

# Builds the solution with the specified configuration (default: Debug)
[group('Build and Test')]
build *args:
    echo "Building {{ BLUE }}{{ solution_file }}{{ NORMAL }} with {{ YELLOW }}{{ build_configuration }}{{ NORMAL }}..."
    dotnet build "{{ solution_file }}" --configuration "{{ build_configuration }}" {{ args }}

# Builds the standalone persistence sample
[group('Samples')]
samples-build *args:
    echo "Building {{ BLUE }}samples/Acme.Persistence{{ NORMAL }}..."
    dotnet build samples/Acme.Persistence/Acme.Persistence.csproj {{ args }}

# Runs the standalone persistence sample (builds it first)
[group('Samples')]
samples *args:
    echo "Running {{ BLUE }}samples/Acme.Persistence{{ NORMAL }}..."
    dotnet run --project samples/Acme.Persistence/Acme.Persistence.csproj -- {{ args }}

# Builds the solution-blueprint sample, runs its tests, then runs its Worker's import
[group('Samples')]
samples-shop *args:
    echo "Building and testing {{ BLUE }}samples/Acme.Shop{{ NORMAL }}..."
    dotnet test --solution samples/Acme.Shop/src/Acme.Shop.slnx {{ args }}
    dotnet run --project samples/Acme.Shop/src/src/Worker/Worker.csproj --no-build

# Restore NuGet packages for the solution
[group('Build and Test')]
restore *args:
    dotnet restore {{ solution_file }} {{ args }}

# The reference implementation holds no shared external resource, so test modules are free to run in
# parallel; append --max-parallel-test-modules 1 if a future suite needs serialisation.
# Runs tests for the solution with the specified configuration (default: Debug)
[group('Build and Test')]
test filter="/*/*/*/*/" *args:
    echo "Running tests for {{ BLUE }}{{ test_solution }}{{ NORMAL }} with {{ YELLOW }}{{ build_configuration }}{{ NORMAL }}..."
    dotnet test --solution "{{ test_solution }}" --configuration "{{ build_configuration }}" --treenode-filter={{ filter }} {{ args }}

# Cleans the solution with the specified configuration (default: Debug)
[group('Build and Test')]
clean *args:
    echo "Cleaning {{ BLUE }}{{ solution_file }}{{ NORMAL }} with {{ YELLOW }}{{ build_configuration }}{{ NORMAL }}..."
    dotnet clean "{{ solution_file }}" --configuration "{{ build_configuration }}" {{ args }}

# -----------------------------------------------------------------------------
# Formatting
# -----------------------------------------------------------------------------

# Checks for linting issues in the root folder
[group('Formatting')]
lint-check:
    echo "Linting checking {{ BLUE }}root folder{{ NORMAL }}..."
    dotnet csharpier check .

# Fixes linting issues in the root folder
[group('Formatting')]
lint-fix:
    echo "Linting fixing {{ BLUE }}root folder{{ NORMAL }}..."
    dotnet csharpier format .

# -----------------------------------------------------------------------------
# Versioning and Release
# -----------------------------------------------------------------------------

# Displays the current version of the project.
# Requires Bun.
[group('Versioning and Release')]
version:
    bun -e "console.log('Current Version: {{ GREEN }}' + require('./package.json').version + '{{ NORMAL }}')"

# -----------------------------------------------------------------------------
# Organisation
# -----------------------------------------------------------------------------

# Prints what changed in the organisation since the committed snapshot was taken
[group('Organisation')]
org-inventory *args:
    echo "Reading {{ BLUE }}purview-dev{{ NORMAL }} at main..."
    node skills/purview-org-harvest/scripts/inventory.mjs {{ args }}

# Regenerates .config/org-inventory.json from the organisation; commit the diff with the harvest
[group('Organisation')]
org-inventory-write *args:
    echo "Rewriting {{ BLUE }}.config/org-inventory.json{{ NORMAL }}..."
    node skills/purview-org-harvest/scripts/inventory.mjs --write {{ args }}

# Lists every project's skills and packages; --select <project> prints its install, --install runs it
[group('Organisation')]
estate *args:
    node skills/purview-estate-catalogue/scripts/catalogue.mjs {{ args }}

# -----------------------------------------------------------------------------
# Dependencies
# -----------------------------------------------------------------------------

# Checks Directory.Packages.props against the four layout rules; exits 1 on a finding
[group('Dependencies')]
versions-check *args:
    echo "Checking {{ BLUE }}Directory.Packages.props{{ NORMAL }}..."
    node skills/purview-central-package-management/scripts/versions.mjs --check Directory.Packages.props templates/Directory.Packages.props samples/Directory.Packages.props samples/Acme.Shop/Directory.Packages.props {{ args }}

# Sorts every group in Directory.Packages.props, then reports what still needs a decision
[group('Dependencies')]
versions-write *args:
    echo "Sorting {{ BLUE }}Directory.Packages.props{{ NORMAL }}..."
    node skills/purview-central-package-management/scripts/versions.mjs --write Directory.Packages.props templates/Directory.Packages.props samples/Directory.Packages.props samples/Acme.Shop/Directory.Packages.props {{ args }}

# -----------------------------------------------------------------------------
# System / Shell
# -----------------------------------------------------------------------------

# Opens the solution in the default associated application
[group('Utilities')]
vs:
    echo "Opening {{ BLUE }}{{ solution_file }}{{ NORMAL }}..."
    open "{{ solution_file }}"

# Opens the root folder in Visual Studio Code
[group('Utilities')]
code:
    echo "Opening {{ BLUE }}Visual Studio Code{{ NORMAL }}..."
    code "{{ root_folder }}"

# Clean up the repository by removing build artifacts, bin/obj folders etc, and shutting down the build server
[group('Utilities')]
scrub:
    find . -type d \( -name bin -o -name obj \) -exec rm -rf {} +
    just clean
    just restore --force-evaluate
    dotnet build-server shutdown
