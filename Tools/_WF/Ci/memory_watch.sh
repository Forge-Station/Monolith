#!/usr/bin/env bash
# Prints the runner's memory into the CI log every minute until the given stop file exists, so a shard whose runner
# is lost still shows how full it got. Usage: memory_watch.sh <stop-file> [seconds]
stop=$1
every=${2:-60}
while :; do
  for ((i = 0; i < every; i++)); do
    [ -e "$stop" ] && exit 0
    sleep 1
  done
  mem=$(free -m | awk '/^Mem:/ {printf "%d/%d MB", $3, $2} /^Swap:/ {printf ", swap %d MB", $3}')
  top=$(ps -eo rss=,comm= --sort=-rss | head -1 | awk '{printf "%s %d MB", $2, $1 / 1024}')
  echo "[memory] $(date -u +%H:%M:%S) used $mem, largest $top"
done
