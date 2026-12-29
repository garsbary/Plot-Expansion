#requires -Version 7.0
param([switch]$WithCore)
# Replay existing evidence. All mutations are in memory.
$ErrorActionPreference = 'Stop'
$checker = Join-Path $PSScriptRoot '../scripts/Test-VisitLog.ps1'
$archive = Join-Path $PSScriptRoot 'reports/m2-s01/evidence.txt'
$history = Get-Content -LiteralPath $archive -Encoding utf8
$cases = 0
function Verify($title, $source, $code, $needle, $section = '', $full = $false) {
    $result = & $checker -InputLines $source -Section $section -VisitsOnly:(!$full) -M2Replay:($section -in 'm2a','m2b')
    if ($LASTEXITCODE -ne $code -or !($result -match $needle) -or $result -match '读取或解析失败') {
        throw "$title 期望 $code / $needle，实际 $LASTEXITCODE / $($result -join ' | ')"
    }
    $script:cases++
    "[通过] $title"
}

Verify 'M1 历史脚本失败' (Get-Content "$PSScriptRoot/reports/m1-c-2-retest1/attempts.txt") 1 'T18 restore rejects'
Verify '仅有近况，不能证明离场' $history 2 '流程未闭合' 'slot 17'
Verify '收费交接不符合 F-27' $history 1 'F-27' 'slot 19'
Verify '同帧计数未清零' $history 1 '计数非零' 'slot 20'
Verify '直收成功但普通按铃来源缺失' $history 2 '普通离场缺按铃来源' 'slotC'
Verify '读档标记并非状态对照' $history 2 '缺跨进程成对状态' 'reloadC'
Verify '空文件' @() 2 '为空'
Verify '分段不存在' $history 2 '找不到' 'missing'
$slot = (($history -join "`n") -split '## slotC ')[1].Split('## reloadC')[0] -split "`n"
$visits = @($slot -match '^\[S01\] f=\d+ n=[12] ')
Verify '两条直收链路' $visits 0 '通过 3 / 失败 0 / 无法判定 0'
Verify '双击落入出售' ($visits -replace 'menu bell','menu after-sell') 1 '近况误调用出售'
Verify '缺加载证据' $visits 2 '初始化缺失' '' $true
Verify '缺离场' ($visits -notmatch 'exit detached') 2 '未闭合'
Verify '缺数值快照' ($visits -replace ' evidence=0','') 2 '缺 evidence'
Verify '同客断裂' ($visits -replace 'menu bell same=True','menu bell same=False') 1 '实例引用异常'
Verify '重复结算' ($visits + @($visits -match 'n=2 handoff direct-after')) 1 '重复 handoff direct-after'
Verify '误付款' ($visits -replace 'count=0 same=True cash=584','count=0 same=True cash=617') 1 'cash 改变'
Verify '二次出现近况允许，三次拒绝' ($visits + @($visits -match 'f=28965 n=2 menu shown')) 1 '重复 menu shown'
Verify '模组异常' ($visits + '[S01] NullReferenceException: fixture') 1 '模组错误'
Verify '未知警告保留' ($visits + 'Warning: fixture') 2 '来源未明警告'
Verify '历史背景提示不掩盖模组错误' ($visits + 'Duplicate key detected: retired_farmer. Entry skipped.' + '[Plot Expansion]: Error fixture') 1 '模组错误'
Verify '缺直收计数' ($visits -replace ' count=0','') 2 '缺直收结果计数'
Verify '直收误切购买' ($visits -replace 'intent=DIALOGUE','intent=BUY') 1 '对话意向异常'
Verify '直收缺样品标记' ($visits -replace ' contraband=True','') 2 '缺有效对话上柜证据'
Verify '明确不可售' ($visits -replace 'canSell=True','canSell=False') 1 '可售或违禁标记异常'
Verify '提前解绑' ($visits -replace 'menu bell','menu detached') 1 '选项前遣散'
Verify '多个新局不可拼接' (@('[S01] new slot=1','[S01] new slot=2') + $visits) 2 '多会话'
Verify '全量模式要求普通顾客' $visits 2 '缺场景 普通顾客' '' $true
$normal = @($slot -match ' n=3 ')
$bell = $normal[-1] -replace 'normal detached same=False','normal bell same=True'
$full = @('[Plot Expansion]: Init：Plot Expansion v0.1.0','[Plot Expansion]: OnEnable：加载成功',
    '[Plot Expansion]: OnEnable：状态服务已创建','[Plot Expansion]: OnEnable：已订阅生命周期',
    '[ModLoader] Initialized: Plot Expansion v0.1.0') + $visits + $normal[0..2] + $bell + $normal[-1]
Verify '模拟补齐加载和普通按铃标记' $full 0 'n=3 单件' '' $true
Verify '普通顾客重复成交' ($full -replace 'cash=601','cash=618') 1 '普通成交 cash' '' $true
$recheck = Get-Content "$PSScriptRoot/reports/m2-s01/recheck.txt"
Verify '实机双击误出售' $recheck 1 '近况误调用出售' 'runD' $true
Verify '修复后保留退出错误待归因' $recheck 2 '通过 5 / 失败 0 / 无法判定 1' 'runE' $true
$clean = $recheck -notmatch '^Curl error 42'
Verify '取消后重试一次' $clean 0 '空台取消后重试' 'runE' $true
Verify '缺取消证据仍拒绝重复' ($clean -notmatch 'empty-cancel') 1 '重复 handoff direct-ready' 'runE'
Verify '取消期间快照变化' ($clean -replace 'empty-cancel same=True cash=567','empty-cancel same=True cash=568') 1 'cash 改变' 'runE'
$m2 = Get-Content "$PSScriptRoot/reports/m2-interaction/evidence.txt" -Encoding utf8
Verify '旧构建卡在帮助' $m2 2 '回放不完整' 'm2a'
Verify '三次交互回放' ($m2 -replace 'slot=17','slot=20') 0 '三次来访' 'm2b'
Verify '重复离场' ($m2 + $m2[-1]) 1 '重复 dismiss' 'm2b'
Verify '首访误开求助' ($m2 -replace 'menu=1 shown help=False','menu=1 shown help=True') 1 '0 级开放' 'm2b'
Verify '缺少成交' ($m2 -notmatch 'bought=') 2 '回放不完整' 'm2b'
$p0 = Get-Content "$PSScriptRoot/reports/s09-s08/purchase.txt"
Verify '四日售卖拦截' $p0 0 'D23 同帧'
Verify '预算漂移' ($p0 -replace 'can=False budget=100','can=False budget=99') 1 '失败.*D12'
Verify '违规成交' ($p0 -replace 'bought=0','bought=1') 1 '失败.*D11'
Verify '缺重摆证据' ($p0 -notmatch 'attempt=1') 2 '证据不全'
Verify '对照客改变' ($p0 -replace 'unchanged=True','unchanged=False') 1 '失败.*D16'
"日志回归通过 $cases 项"
if ($WithCore) {
    & dotnet run --project (Join-Path $PSScriptRoot 'PlotExpansion.Tests') -c Release
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
exit 0
