// Add aggregate statement coverage to Go's per-file HTML report.
// Run inside the service module after go tool cover has generated the HTML.
package main

import (
	"bufio"
	"fmt"
	"os"
	"strconv"
	"strings"
)

func main() {
	if len(os.Args) != 3 {
		panic("usage: go run go-coverage-summary.go coverage.out index.html")
	}
	profile, err := os.Open(os.Args[1])
	if err != nil {
		panic(err)
	}
	defer profile.Close()
	var covered, total int64
	scanner := bufio.NewScanner(profile)
	if !scanner.Scan() || !strings.HasPrefix(scanner.Text(), "mode: ") {
		panic("invalid coverage profile")
	}
	for scanner.Scan() {
		fields := strings.Fields(scanner.Text())
		if len(fields) != 3 {
			panic("invalid coverage block")
		}
		statements, err := strconv.ParseInt(fields[1], 10, 64)
		if err != nil {
			panic(err)
		}
		count, err := strconv.ParseInt(fields[2], 10, 64)
		if err != nil {
			panic(err)
		}
		total += statements
		if count > 0 {
			covered += statements
		}
	}
	if err := scanner.Err(); err != nil {
		panic(err)
	}
	if total == 0 {
		panic("coverage profile contains no statements")
	}
	html, err := os.ReadFile(os.Args[2])
	if err != nil {
		panic(err)
	}
	if !strings.Contains(string(html), "<body>") {
		panic("unexpected Go HTML report")
	}
	percent := float64(covered) * 100 / float64(total)
	banner := fmt.Sprintf(`<style>#topbar{top:64px!important}#content{margin-top:114px!important}#coverage-summary{position:fixed;top:0;left:0;right:0;min-height:48px;padding:8px 12px;background:#152238;color:#eef5ff;font:14px sans-serif;z-index:2}#coverage-summary small{display:block;margin-top:6px}</style><div id="coverage-summary"><strong>Overall statement coverage: %.1f%% (%d / %d)</strong><small>All packages included. Select a source file below; file0 is the API entry point. Go coverage does not measure branch coverage.</small></div>`, percent, covered, total)
	result := strings.Replace(string(html), "<body>", "<body>"+banner, 1)
	if err := os.WriteFile(os.Args[2], []byte(result), 0644); err != nil {
		panic(err)
	}
	fmt.Printf("Overall statement coverage: %.1f%% (%d / %d)\n", percent, covered, total)
}
