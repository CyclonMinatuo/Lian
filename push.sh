#!/bin/bash
# 《殓》双远程推送：GitHub 与 Gitee
# 用法：./push.sh [分支名]     默认 main
# 说明：GitHub 先试直连、失败再走本机代理；Gitee 直连。

set -u
cd "$(dirname "$0")" || exit 1
BRANCH="${1:-main}"
FAIL=0

push_github() {
    printf '  GitHub ... '
    if GIT_TERMINAL_PROMPT=0 git -c credential.helper=wincred \
        -c http.https://github.com.proxy= push origin "$BRANCH" >/dev/null 2>&1; then
        echo "OK（直连）"; return
    fi
    if curl -s --max-time 4 -x http://127.0.0.1:7890 -o /dev/null https://github.com; then
        if GIT_TERMINAL_PROMPT=0 git -c credential.helper=wincred \
            -c http.proxy=http://127.0.0.1:7890 \
            -c http.https://github.com.proxy=http://127.0.0.1:7890 \
            push origin "$BRANCH" >/dev/null 2>&1; then
            echo "OK（代理）"; return
        fi
    fi
    echo "失败（直连与代理都不通）"; FAIL=1
}

push_gitee() {
    printf '  Gitee  ... '
    if GIT_TERMINAL_PROMPT=0 git -c credential.helper=wincred \
        push gitee "$BRANCH" >/dev/null 2>&1; then
        echo "OK"
    else
        echo "失败"; FAIL=1
    fi
}

echo "推送 $BRANCH 到两个远程："
push_github
push_gitee

[ "$FAIL" -eq 0 ] && echo "全部完成" || { echo "有失败项，见上"; exit 1; }
