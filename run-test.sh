#!/usr/bin/env bash

SERVICE_NAME="$1"

DOTNET_SERVICES=(
    "identity-service"
    "profile-service"
    "academic-taxonomy-service"
    "content-service"
    "governance-service"
)

GO_SERVICES=(
    "interaction-service"
    "communication-service"
    "feed-service"
    "marketplace-service"
    "storage-service"
)

ALL_SERVICES=("${DOTNET_SERVICES[@]}" "${GO_SERVICES[@]}")

run_dotnet_test() {
    local service="$1"
    echo "=========================================="
    echo " Running Tests & Coverage for .NET: $service"
    echo "=========================================="
    
    local service_path="services/$service"
    if [ ! -d "$service_path" ]; then
        echo "Error: Directory '$service_path' not found."
        return
    fi

    local coverage_results_dir="$service_path/coverage-results"
    local report_dir="coverage-report-$service"

    echo "Executing dotnet test..."
    dotnet test "$service_path" --collect:"XPlat Code Coverage" --results-directory "$coverage_results_dir"

    xml_files=$(find "$coverage_results_dir" -name "*.xml" 2>/dev/null || true)
    if [ -n "$xml_files" ]; then
        echo "Generating HTML Coverage Report with ReportGenerator..."
        reportgenerator -reports:"$coverage_results_dir/**/*.xml" \
                          -targetdir:"$report_dir" \
                          -reporttypes:"Html;MarkdownSummary" \
                          -filefilters:"-*Migrations*;-*Program.cs;-*.g.cs;-*Dto.cs;-*DTO.cs" \
                          -classfilters:"-*Migrations*;-*Program;-*Dto;-*DTO"
        echo "SUCCESS! Coverage report generated at: $report_dir/index.html"
    else
        echo "No coverage XML files generated (No unit test projects yet for $service)."
    fi
}

run_go_test() {
    local service="$1"
    echo "=========================================="
    echo " Running Tests & Coverage for Go: $service"
    echo "=========================================="
    
    local service_path="services/$service"
    if [ ! -d "$service_path" ]; then
        echo "Error: Directory '$service_path' not found."
        return
    fi

    (
        cd "$service_path" || exit
        echo "Executing go test..."
        go test -v -coverprofile=coverage.out ./...
        go tool cover -func=coverage.out
        go tool cover -html=coverage.out -o coverage.html
        echo "SUCCESS! HTML report generated at: $service_path/coverage.html"
    )
}

if [ -z "$SERVICE_NAME" ]; then
    echo ""
    echo "Select a Service to Run Unit Tests & Generate Report:"
    echo ""
    idx=1
    for s in "${ALL_SERVICES[@]}"; do
        type=".NET"
        if [[ " ${GO_SERVICES[*]} " =~ " ${s} " ]]; then
            type="Go  "
        fi
        echo "  [$idx] [$type] $s"
        idx=$((idx + 1))
    done
    echo "  [A]  Run All Services"
    echo "  [Q]  Quit"
    echo ""
    read -rp "Enter option number or name (e.g. 1 or identity): " selection

    if [[ "$selection" =~ ^[Qq]$ ]]; then
        exit 0
    elif [[ "$selection" =~ ^[Aa]$ ]]; then
        SERVICE_NAME="all"
    elif [[ "$selection" =~ ^[0-9]+$ ]] && [ "$selection" -ge 1 ] && [ "$selection" -le "${#ALL_SERVICES[@]}" ]; then
        SERVICE_NAME="${ALL_SERVICES[$((selection - 1))]}"
    else
        SERVICE_NAME="$selection"
    fi
fi

if [ "$SERVICE_NAME" = "all" ]; then
    for s in "${DOTNET_SERVICES[@]}"; do run_dotnet_test "$s"; done
    for s in "${GO_SERVICES[@]}"; do run_go_test "$s"; done
else
    matched=""
    for s in "${ALL_SERVICES[@]}"; do
        if [[ "$s" == *"$SERVICE_NAME"* ]]; then
            matched="$s"
            break
        fi
    done

    if [ -n "$matched" ]; then
        if [[ " ${DOTNET_SERVICES[*]} " =~ " ${matched} " ]]; then
            run_dotnet_test "$matched"
        else
            run_go_test "$matched"
        fi
    else
        echo "Unknown service '$SERVICE_NAME'. Available services:"
        for s in "${ALL_SERVICES[@]}"; do echo " - $s"; done
    fi
fi
