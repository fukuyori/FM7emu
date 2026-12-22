#!/bin/zsh -l
# Run locally on the Mac so macOS can request consent from its GUI user. MIT.
set -eu
task_root="${0:A:h:h}"
cd "$task_root"
capture_mode="${1:-probe}"
case "$capture_mode" in
  --help)
    printf '%s\n' 'Usage: run-macos-audio-capture.command [probe|full]' \
      'probe: 60-frame stop1 ABBA (default); full: 600-frame queued and stop1 ABBA.' \
      'Run from a local Mac Terminal, not SSH. Authorize system audio capture when asked.' \
      'Captures only launched Sigma processes. Does not change output device or volume.'
    exit 0 ;;
  probe|full) ;;
  *) printf '%s\n' 'Unknown mode. Use --help.' >&2; exit 2 ;;
esac
if [[ ! -x build/macos-audio-tap ]]; then
  printf '%s\n' '収録診断が見つかりません。ロクへ連絡してください。' >&2
  exit 1
fi
if [[ -n "${SSH_CONNECTION:-}" ]]; then
  printf '%s\n' 'SSHではmacOSが録音の許可を拒否します。MacのローカルTerminalから実行してください。' >&2
  exit 1
fi
printf '%s\n' '指定したSigmaの音声だけを記録します。マイクや既定出力・音量は変更しません。' \
  'macOSの音声録音の許可画面が出た場合は、内容を確認して許可してください。'
capture_stamp="$(date +%Y%m%d-%H%M%S)-$$"
if [[ "$capture_mode" = probe ]]; then
  capture_label="macos-local-probe-$capture_stamp"
  python3 tools/record-macos-native-audio.py --frames 60 --label "$capture_label" --exit-mode stop1
  printf '\n収録を保存しました。ロクが解析してから合否を判断します。\n%s\n' "build/macos-native-capture/$capture_label"
else
  for capture_exit_mode in queued stop1; do
    capture_label="macos-local-$capture_exit_mode-$capture_stamp"
    python3 tools/record-macos-native-audio.py --frames 600 --label "$capture_label" --exit-mode "$capture_exit_mode"
    printf '\n収録保存先: %s\n' "build/macos-native-capture/$capture_label"
  done
  printf '%s\n' '2方式の収録を保存しました。合否は受理PCMとの解析後に判断します。'
fi
