using System.Globalization;
using ClaudeUsageTray.Models;

namespace ClaudeUsageTray.Services;

public static class Loc
{
    private static string Lang;

    public static event Action? LanguageChanged;

    static Loc()
    {
        Lang = DetectSystemLang();
    }

    private static string DetectSystemLang()
    {
        var culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        return culture switch { "ko" => "ko", "zh" => "zh", "ja" => "ja", _ => "en" };
    }

    public static void SetLanguage(string langCode)
    {
        Lang = langCode == "system" ? DetectSystemLang() : langCode;
        LanguageChanged?.Invoke();
    }

    public static string CurrentLang => Lang;

    public static string AgentUsageTitle => Lang switch
    {
        "ko" => "AI 에이전트 사용량",
        "zh" => "AI 代理使用量",
        "ja" => "AI エージェント使用量",
        _ => "AI Agent Usage"
    };

    public static string ClaudeUsageTitle => Lang switch
    {
        "ko" => "Claude 사용량",
        "zh" => "Claude 用量",
        "ja" => "Claude 使用量",
        _ => "Claude Usage"
    };

    public static string CodexUsageTitle => Lang switch
    {
        "ko" => "Codex 사용량",
        "zh" => "Codex 用量",
        "ja" => "Codex 使用量",
        _ => "Codex Usage"
    };

    public static string ProviderSection => Lang switch
    {
        "ko" => "차트 표시 기준",
        "zh" => "图表显示基准",
        "ja" => "チャート表示基準",
        _ => "Chart Display Base"
    };

    public static string ProviderClaude => Lang switch
    {
        "ko" => "Claude",
        "zh" => "Claude",
        "ja" => "Claude",
        _ => "Claude"
    };

    public static string ProviderCodex => Lang switch
    {
        "ko" => "Codex (ChatGPT plan)",
        "zh" => "Codex (ChatGPT plan)",
        "ja" => "Codex (ChatGPT plan)",
        _ => "Codex (ChatGPT plan)"
    };

    public static string ProviderCodexNote => Lang switch
    {
        "ko" => "ChatGPT plan 기준 · 로컬 Codex 세션 데이터",
        "zh" => "基于 ChatGPT plan · 本地 Codex 会话数据",
        "ja" => "ChatGPT plan 基準 · ローカル Codex セッションデータ",
        _ => "Based on ChatGPT plan · local Codex session data"
    };

    /// <summary>Antigravity 상세 하단 안내 — Codex·OpenCode 의 같은 자리 문구와 같은 톤.</summary>
    public static string ProviderAntigravityNote => Lang switch
    {
        "ko" => "Google 계정 할당량 기준 · Antigravity 공식 수치",
        "zh" => "基于 Google 账号配额 · Antigravity 官方数据",
        "ja" => "Google アカウントの割当基準 · Antigravity 公式数値",
        _ => "Based on the Google account quota · official Antigravity figures"
    };

    // Header
    public static string AppTitle => ClaudeUsageTitle;

    public static string Updated => Lang switch
    {
        "ko" => "업데이트",
        "zh" => "已更新",
        "ja" => "更新",
        _ => "Updated"
    };

    public static string Refreshing => Lang switch
    {
        "ko" => "새로고침 중...",
        "zh" => "刷新中...",
        "ja" => "更新中...",
        _ => "Refreshing..."
    };

    // Sections
    public static string ApiQuota => Lang switch
    {
        "ko" => "API 할당량",
        "zh" => "API 配额",
        "ja" => "API クォータ",
        _ => "API Quota"
    };

    public static string UsageQuota => Lang switch
    {
        "ko" => "사용량 할당량",
        "zh" => "用量配额",
        "ja" => "使用量クォータ",
        _ => "Usage Quota"
    };

    public static string TodayTokens => Lang switch
    {
        "ko" => "오늘의 토큰",
        "zh" => "今日令牌",
        "ja" => "本日のトークン",
        _ => "Today's Tokens"
    };

    // Windows — 게이지 행 이름. 한·중·일은 "윈도우/窗口/ウィンドウ" 를 붙이지 않는다(#359): 옆에 막대·"… 후 초기화" 가 있어
    // 기간만으로 뜻이 서고, 같은 화면의 "Fable · 주간" 과 톤이 맞는다. 영어는 "window" 가 자연스러운 말이라 그대로 둔다.
    public static string FiveHourWindow => Lang switch
    {
        "ko" => "5시간",
        "zh" => "5小时",
        "ja" => "5時間",
        _ => "5-Hour Window"
    };

    public static string SevenDayWindow => Lang switch
    {
        "ko" => "7일",
        "zh" => "7天",
        "ja" => "7日間",
        _ => "7-Day Window"
    };

    // v1.26.0: Codex 의 primary/secondary 처럼 윈도우 의미가 플랜별로 가변인 경우용 라벨.
    // Anthropic 의 5h/7d 처럼 시간 기반으로 단정할 수 없는 케이스에 사용.
    public static string ShortWindow => Lang switch
    {
        "ko" => "단기 한도",
        "zh" => "短期额度",
        "ja" => "短期枠",
        _ => "Short window"
    };

    public static string LongWindow => Lang switch
    {
        "ko" => "장기 한도",
        "zh" => "长期额度",
        "ja" => "長期枠",
        _ => "Long window"
    };

    // window_minutes 를 사람이 읽는 창 라벨로 변환한다(예: 10080→"주간", 300→"5시간"; 영어는 "Weekly window").
    // 창 길이를 모르면 "단기 한도"로 폴백한다.
    public static string CodexWindowLabel(int? windowMinutes)
    {
        if (windowMinutes is not int m || m <= 0)
            return ShortWindow;

        if (m % 10080 == 0)
        {
            int weeks = m / 10080;
            return Lang switch
            {
                "ko" => weeks == 1 ? "주간" : $"{weeks}주",
                "zh" => weeks == 1 ? "每周" : $"{weeks}周",
                "ja" => weeks == 1 ? "週間" : $"{weeks}週間",
                _ => weeks == 1 ? "Weekly window" : $"{weeks}-week window"
            };
        }
        if (m % 1440 == 0)
        {
            int days = m / 1440;
            return Lang switch
            {
                "ko" => $"{days}일",
                "zh" => $"{days}天",
                "ja" => $"{days}日",
                _ => $"{days}-day window"
            };
        }

        int hours = Math.Max(1, m / 60);
        return Lang switch
        {
            "ko" => $"{hours}시간",
            "zh" => $"{hours}小时",
            "ja" => $"{hours}時間",
            _ => $"{hours}-hour window"
        };
    }

    // Token labels
    public static string Input => Lang switch
    {
        "ko" => "입력",
        "zh" => "输入",
        "ja" => "入力",
        _ => "Input"
    };

    public static string Output => Lang switch
    {
        "ko" => "출력",
        "zh" => "输出",
        "ja" => "出力",
        _ => "Output"
    };

    public static string CacheRead => Lang switch
    {
        "ko" => "캐시 읽기",
        "zh" => "缓存读取",
        "ja" => "キャッシュ読み取り",
        _ => "Cache Read"
    };

    public static string CacheWrite => Lang switch
    {
        "ko" => "캐시 쓰기",
        "zh" => "缓存写入",
        "ja" => "キャッシュ書き込み",
        _ => "Cache Write"
    };

    public static string InputTooltip => Lang switch
    {
        "ko" => "사용자가 보낸 질문, 코드, 지시사항 등 모델에 전달된 텍스트량입니다.",
        "zh" => "用户发送的问题、代码、指令等传递给模型的内容分量。",
        "ja" => "ユーザーが送信した質問、コード、指示などモデルに渡されたテキスト量です。",
        _ => "The amount of text sent to the model, such as questions, code, and instructions."
    };

    public static string OutputTooltip => Lang switch
    {
        "ko" => "사용자의 질문에 대해 Claude 모델이 생성하여 답변한 텍스트량입니다.",
        "zh" => "Claude 模型针对用户问题生成并回答的内容分量。",
        "ja" => "ユーザーの質問に対して Claude モデルが生成して回答したテキスト量です。",
        _ => "The amount of text generated by the Claude model in response to the user's question."
    };

    public static string CacheReadTooltip => Lang switch
    {
        "ko" => "이전 대화 내용이 서버에 저장되어 있어, 다시 계산하지 않고 재사용된 분량입니다. (비용과 시간이 절약됩니다.)",
        "zh" => "以前的对话内容已存储在服务器中，无需重新计算即可重用的分量。（节省成本和时间）",
        "ja" => "以前の会話内容がサーバーに保存されており、再計算せずに再利用された分量です。（コストと時間の節約になります）",
        _ => "Content from previous conversations stored on the server and reused without re-computation. (Saves time and cost)"
    };

    public static string CacheWriteTooltip => Lang switch
    {
        "ko" => "다음에 질문할 때 재사용할 수 있도록 현재 질문 내용의 일부를 서버 캐시에 새롭게 저장한 분량입니다.",
        "zh" => "将当前提问内容的一部分新存储到服务器缓存中，以便下次提问时重用。",
        "ja" => "次回質問時に再利用できるよう、現在の質問内容の一部をサーバーキャッシュに新しく保存した分量です。",
        _ => "Content from the current request newly stored in the server cache for reuse in future requests."
    };

    public static string Tokens => Lang switch
    {
        "ko" => "토큰",
        "zh" => "令牌",
        "ja" => "トークン",
        _ => "tokens"
    };

    // Buttons
    public static string Refresh => Lang switch
    {
        "ko" => "새로고침",
        "zh" => "刷新",
        "ja" => "更新",
        _ => "Refresh"
    };

    /// <summary>펼친 공급자 카드의 접기 버튼(#403).</summary>
    public static string Collapse => Lang switch
    {
        "ko" => "접기",
        "zh" => "收起",
        "ja" => "折りたたむ",
        _ => "Collapse"
    };

    public static string Settings => Lang switch
    {
        "ko" => "설정",
        "zh" => "设置",
        "ja" => "設定",
        _ => "Settings"
    };

    public static string Quit => Lang switch
    {
        "ko" => "종료",
        "zh" => "退出",
        "ja" => "終了",
        _ => "Quit"
    };

    // Footer
    public static string Sessions(int count) => Lang switch
    {
        "ko" => $"오늘 {count}개 세션",
        "zh" => $"今日 {count} 个会话",
        "ja" => $"本日 {count} セッション",
        _ => $"{count} session(s) today"
    };

    // 오늘 세션 목록
    public static string SessionListEmpty => Lang switch
    {
        "ko" => "이 PC 에 오늘 기록된 세션이 없습니다",
        "zh" => "本机今日没有会话记录",
        "ja" => "この PC に本日のセッション記録はありません",
        _ => "No sessions recorded on this PC today"
    };

    public static string SessionListMore(int count) => Lang switch
    {
        "ko" => $"+{count}개 더",
        "zh" => $"另外 {count} 个",
        "ja" => $"他 {count} 件",
        _ => $"+{count} more"
    };

    /// <summary>다중 PC 합계에는 잡히지만 이 PC 에 트랜스크립트가 없어 목록에 못 넣는 세션 수.</summary>
    public static string SessionListRemoteOnly(int count) => Lang switch
    {
        "ko" => $"다른 PC 세션 {count}개는 목록에 없음",
        "zh" => $"其他电脑的 {count} 个会话不在列表中",
        "ja" => $"他の PC のセッション {count} 件は一覧に含まれません",
        _ => $"{count} session(s) from other PCs not listed"
    };

    /// <summary>
    /// Antigravity 할당량 한 칸의 이름. 서버는 이 값을 영어로만 내려주므로 아는 버킷은 직접 번역한다.
    /// 앱이 모르는 그룹이라도 서버가 그룹 이름을 주면(<paramref name="groupName"/>, 예: "Gemini 4 Argon", #204)
    /// 그 이름에 앱 언어의 창 이름을 붙인다 — 모델 이름은 번역하지 않는 고유 명사다.
    /// 그룹 이름도 모르거나 창 종류를 모르면 null 을 돌려주고, 화면은 서버가 준 문구를 그대로 쓴다.
    /// </summary>
    public static string? AntigravityBucketLabel(string bucketId, string window, string groupName = "")
    {
        var group = AntigravityGroupLabel(bucketId, groupName);
        var span = AntigravityWindowLabel(window);
        if (group is null || span is null) return null;
        return $"{group} · {span}";
    }

    /// <summary>Antigravity 그룹 제목(앱 언어로 번역된 공유 풀 이름 또는 서버 그룹명). 둘 다 모르면 null.</summary>
    public static string? AntigravityGroupLabel(string bucketId, string groupName = "") =>
        AntigravityGroupName(bucketId)
        ?? (string.IsNullOrWhiteSpace(groupName) ? null : groupName.Trim());

    /// <summary>아직 한 번도 쓰지 않아 resetTime 이 없는 창에 붙이는 라벨.</summary>
    public static string AntigravityUnusedWindow => Lang switch
    {
        "ko" => " · 미사용",
        "zh" => " · 未使用",
        "ja" => " · 未使用",
        _ => " · unused"
    };

    /// <summary>Antigravity 상세 게이지 아래 크레딧 줄의 이름 — gemini-cli /stats 의 "Google AI Credits" 와 같은 이름.</summary>
    public static string AntigravityAiCredits => Lang switch
    {
        "ko" => "Google AI 크레딧",
        "zh" => "Google AI 积分",
        "ja" => "Google AI クレジット",
        _ => "Google AI Credits"
    };

    public static string AntigravityAiCreditsTip => Lang switch
    {
        "ko" => "Google One AI 크레딧 잔액입니다. 사용 한도에 도달한 뒤 일부 모델을 계속 쓰면 차감됩니다.",
        "zh" => "Google One AI 积分余额。达到用量上限后继续使用部分模型时会扣除。",
        "ja" => "Google One AI クレジットの残高です。使用上限に達した後も一部のモデルを使い続けると差し引かれます。",
        _ => "Your Google One AI credit balance. Credits are used when you keep using some models after reaching a limit."
    };

    /// <summary>크레딧 잔액이 초과 사용 최소 기준 미만일 때 보여주는 안내.</summary>
    public static string AntigravityAiCreditsMinimumNotice(long minimum)
    {
        var formatted = minimum.ToString("N0", System.Globalization.CultureInfo.CurrentCulture);
        return Lang switch
        {
            "ko" => $"{formatted} 이상부터 초과 사용 가능",
            "zh" => $"超额使用至少需要 {formatted}",
            "ja" => $"超過利用には {formatted} 以上が必要",
            _ => $"Requires {formatted}+ for overage use"
        };
    }

    /// <summary>
    /// 버킷 식별자는 "그룹-창" 형식이다 (gemini-weekly, 3p-5h). 창을 뗀 그룹 키를 정확히 비교한다 —
    /// 앞부분만 보면 gemini 로 시작하는 새 그룹(예: 이미지 생성)이 Gemini 모델 칸과 같은 이름으로 불린다.
    /// </summary>
    private static string? AntigravityGroupName(string bucketId)
    {
        var dash = bucketId.LastIndexOf('-');
        var group = dash > 0 ? bucketId[..dash] : bucketId;

        // 이미지 생성 한도는 요약 응답에서 실제로 확인된 적이 없다. 그런 그룹이 오면 Codex 추가 한도(#182)와
        // 같은 규칙으로 부르고, 이름을 모르는 다른 그룹은 null 을 돌려 서버 문구를 그대로 쓰게 한다.
        if (group.Contains("image", StringComparison.OrdinalIgnoreCase))
            return CodexImageGenerationLimit;

        if (group.Equals("gemini", StringComparison.OrdinalIgnoreCase))
        {
            return Lang switch
            {
                "ko" => "Gemini 모델",
                "zh" => "Gemini 模型",
                "ja" => "Gemini モデル",
                _ => "Gemini Models"
            };
        }

        // Google 이 자사 모델과 구분해 부르는 이름(third-party) 이 3p 다.
        if (group.Equals("3p", StringComparison.OrdinalIgnoreCase))
        {
            return Lang switch
            {
                "ko" => "Claude · GPT 모델",
                "zh" => "Claude 和 GPT 模型",
                "ja" => "Claude・GPT モデル",
                _ => "Claude and GPT models"
            };
        }

        return null;
    }

    /// <summary>
    /// 창 이름 — 다른 provider 의 "5시간 / 7일" 과 같은 자리에 오므로 같은 톤으로 짧게 쓴다.
    /// 게이지가 사용률을 보여주므로 "잔여량"이라고 부르지 않는다(값의 방향이 반대로 읽힌다).
    /// </summary>
    public static string? AntigravityWindowLabel(string window) => (window ?? "").Trim().ToLowerInvariant() switch
    {
        "weekly" => QuotaWindowShortName(10080),
        "5h" => QuotaWindowShortName(300),
        _ => null
    };

    /// <summary>
    /// 게이지 행 이름 뒤에 붙는 짧은 창 이름 ("주간", "5시간") — Antigravity 행과 Codex 추가 한도 행이 같이 쓴다.
    /// 창 길이를 모르면 null — 이름만 쓰고 창을 지어내지 않는다.
    /// </summary>
    public static string? QuotaWindowShortName(int? windowMinutes)
    {
        if (windowMinutes is not int m || m <= 0)
            return null;

        if (m % 10080 == 0)
        {
            int weeks = m / 10080;
            return Lang switch
            {
                "ko" => weeks == 1 ? "주간" : $"{weeks}주",
                "zh" => weeks == 1 ? "每周" : $"{weeks} 周",
                "ja" => weeks == 1 ? "週間" : $"{weeks}週間",
                _ => weeks == 1 ? "Weekly" : $"{weeks}-week"
            };
        }
        if (m % 1440 == 0)
        {
            int days = m / 1440;
            return Lang switch
            {
                "ko" => $"{days}일",
                "zh" => $"{days} 天",
                "ja" => $"{days}日",
                _ => $"{days}-day"
            };
        }
        // 시간으로 나누어떨어지지 않으면 분으로 — 90분 창을 "1시간"으로 내려 부르지 않는다.
        if (m % 60 != 0)
        {
            return Lang switch
            {
                "ko" => $"{m}분",
                "zh" => $"{m} 分钟",
                "ja" => $"{m}分",
                _ => $"{m}-minute"
            };
        }

        int hours = m / 60;
        return Lang switch
        {
            "ko" => $"{hours}시간",
            "zh" => $"{hours} 小时",
            "ja" => $"{hours}時間",
            _ => $"{hours}-hour"
        };
    }

    /// <summary>추가 한도 행 이름 — "이미지 생성 · 주간". 창 길이를 모르면 한도 이름만.</summary>
    public static string AdditionalQuotaLabel(string limitName, int? windowMinutes) =>
        QuotaWindowShortName(windowMinutes) is { } window ? $"{limitName} · {window}" : limitName;

    /// <summary>Codex 의 이미지 생성 한도 이름(#182). 서버는 한도 이름을 영어 식별자로만 준다.</summary>
    public static string CodexImageGenerationLimit => Lang switch
    {
        "ko" => "이미지 생성",
        "zh" => "图像生成",
        "ja" => "画像生成",
        _ => "Image generation"
    };


    public static string ResetsIn(string time) => Lang switch
    {
        "ko" => $" · {time} 후 초기화",
        "zh" => $" · {time} 后重置",
        "ja" => $" · {time} 後リセット",
        _ => $" · resets {time}"
    };

    public static string ResetsInEstimated(string time) => Lang switch
    {
        "ko" => $" · 약 {time} 후 초기화(예상)",
        "zh" => $" · 约 {time} 后重置（估算）",
        "ja" => $" · 約 {time} 後リセット（推定）",
        _ => $" · resets ~{time} (estimated)"
    };

    /// <summary>할당량을 아직 조회하지 못했을 때 퍼센트 자리에 들어가는 표기.</summary>
    public static string QuotaUnknownMark => "—";

    /// <summary>할당량 미조회 상태의 요약문 — "0% 사용"으로 단정하지 않기 위한 대체 문구.</summary>
    public static string UsageSummaryUnknown => Lang switch
    {
        "ko" => "사용량을 아직 확인하지 못했습니다",
        "zh" => "尚未获取使用量",
        "ja" => "使用量をまだ取得できていません",
        _ => "Usage not retrieved yet"
    };

    public static string UsageSummary(double usedPercent) => Lang switch
    {
        "ko" => $"{Math.Clamp(usedPercent, 0, 1):P0} 사용 · 잔량 {(1.0 - Math.Clamp(usedPercent, 0, 1)):P0}",
        "zh" => $"已用 {Math.Clamp(usedPercent, 0, 1):P0} · 剩余 {(1.0 - Math.Clamp(usedPercent, 0, 1)):P0}",
        "ja" => $"{Math.Clamp(usedPercent, 0, 1):P0} 使用 · 残り {(1.0 - Math.Clamp(usedPercent, 0, 1)):P0}",
        _ => $"{Math.Clamp(usedPercent, 0, 1):P0} used · {(1.0 - Math.Clamp(usedPercent, 0, 1)):P0} remaining"
    };

    // 시간 진행률 마커 툴팁 — 시간 경과 vs 사용량을 나란히 보여주고, 색(주황=초과)과 일치하는 페이스 판정을 덧붙인다.
    // settled=false(윈도우 초반, 통계적으로 무의미한 구간)면 빠름/여유 판정을 유보하고 "측정 중"으로 표시한다.
    // timePercent=null 은 지금이 창 밖이라 경과 비율 자체를 모른다는 뜻 — 0% 경과라고 단정하지 않는다.
    public static string PaceTip(double? timePercent, double usagePercent, bool settled = true)
    {
        if (timePercent is null)
        {
            double used = Math.Clamp(usagePercent, 0, 1);
            return Lang switch
            {
                "ko" => $"사용 {used:P0} · 창 진행률 알 수 없음",
                "zh" => $"已用 {used:P0} · 无法确定周期进度",
                "ja" => $"使用 {used:P0} · 期間の進捗は不明",
                _ => $"Used {used:P0} · window progress unknown"
            };
        }

        double t = Math.Clamp(timePercent.Value, 0, 1);
        double u = Math.Clamp(usagePercent, 0, 1);
        if (!settled)
        {
            return Lang switch
            {
                "ko" => $"시간 {t:P0} 경과 · 사용 {u:P0} · 페이스 측정 중",
                "zh" => $"时间 {t:P0} · 已用 {u:P0} · 计算节奏中",
                "ja" => $"経過 {t:P0} · 使用 {u:P0} · ペース測定中",
                _ => $"Time {t:P0} · Used {u:P0} · measuring pace"
            };
        }
        int diffPts = (int)Math.Round(Math.Abs(u - t) * 100);
        bool ahead = u - t > 0.005;
        bool behind = t - u > 0.005;
        return Lang switch
        {
            "ko" => $"시간 {t:P0} 경과 · 사용 {u:P0}" + (ahead ? $" · {diffPts}%p 빠름" : behind ? $" · {diffPts}%p 여유" : " · 적정 페이스"),
            "zh" => $"时间 {t:P0} · 已用 {u:P0}" + (ahead ? $" · 快 {diffPts}%p" : behind ? $" · 慢 {diffPts}%p" : " · 节奏适中"),
            "ja" => $"経過 {t:P0} · 使用 {u:P0}" + (ahead ? $" · {diffPts}%p 速い" : behind ? $" · {diffPts}%p 余裕" : " · 適正ペース"),
            _ => $"Time {t:P0} · Used {u:P0}" + (ahead ? $" · {diffPts}pp ahead" : behind ? $" · {diffPts}pp behind" : " · on pace")
        };
    }

    /// <summary>게이지 아래에 그대로 보이는 페이스 한 문장(#403). 견줄 수 없으면 빈 문자열이라 줄이 접힌다.</summary>
    public static string PaceSentence(PaceKind kind, int points) => (kind, Lang) switch
    {
        (PaceKind.Unknown, _) => "",
        (PaceKind.Measuring, "ko") => "페이스 측정 중",
        (PaceKind.Measuring, "zh") => "正在计算节奏",
        (PaceKind.Measuring, "ja") => "ペース測定中",
        (PaceKind.Measuring, _) => "Measuring pace",
        (PaceKind.Under, "ko") => $"시간보다 {points}%p 여유",
        (PaceKind.Under, "zh") => $"比时间进度慢 {points}%p",
        (PaceKind.Under, "ja") => $"経過時間より {points}%p 余裕",
        (PaceKind.Under, _) => $"{points} pts under pace",
        (PaceKind.Over, "ko") => $"시간보다 {points}%p 빠름",
        (PaceKind.Over, "zh") => $"比时间进度快 {points}%p",
        (PaceKind.Over, "ja") => $"経過時間より {points}%p 速い",
        (PaceKind.Over, _) => $"{points} pts ahead of pace",
        (_, "ko") => "적정 페이스",
        (_, "zh") => "节奏适中",
        (_, "ja") => "適正ペース",
        _ => "On pace"
    };

    public static string UpdatedAt(string time) => Lang switch
    {
        "ko" => $"업데이트 {time}",
        "zh" => $"已更新 {time}",
        "ja" => $"更新 {time}",
        _ => $"Updated {time}"
    };

    public static string Usage => Lang switch
    {
        "ko" => "사용량",
        "zh" => "用量",
        "ja" => "使用量",
        _ => "Usage"
    };

    // Notifications (#262) — 제목에 서비스·창·퍼센트, 본문에 초기화 시각. 풍선·ntfy·앱 푸시가 함께 쓴다.
    // 서비스·퍼센트를 앞에 둔다: Android 16 접힌 알림은 제목·계정 이름·시각을 한 줄에 놓아 제목 끝부터 잘리므로,
    // 잘려도 "Claude 90%" 는 남게 한다(에뮬레이터 API 36 에서 확인).
    public static string UsageAlertTitle(string agent, string window, int percent) => $"{agent} {percent}% · {window}";

    /// <summary>알림 제목의 창 이름(UsageAlertTitle 의 window). 앞에 기간뿐인 팝업 행 이름과 달리 "한도" 를 붙인다.</summary>
    public static string AlertWindowFiveHour => Lang switch
    {
        "ko" => "5시간 한도",
        "zh" => "5小时额度",
        "ja" => "5時間枠",
        _ => "5h limit"
    };

    public static string AlertWindowExtra => Lang switch
    {
        "ko" => "추가 사용량",
        "zh" => "额外用量",
        "ja" => "追加使用量",
        _ => "extra usage"
    };

    public static string AlertWindowUsage => Lang switch
    {
        "ko" => "사용량",
        "zh" => "用量",
        "ja" => "使用量",
        _ => "usage"
    };

    /// <summary>clock: "15:30" 또는 "11/21 15:30", remaining: "3h 12m".</summary>
    public static string AlertResetsAt(string clock, string remaining) => Lang switch
    {
        "ko" => $"{clock} 초기화 · {remaining} 남음",
        "zh" => $"{clock} 重置 · 还剩 {remaining}",
        "ja" => $"{clock} にリセット · 残り {remaining}",
        _ => $"Resets at {clock} · {remaining} left"
    };

    /// <summary>리셋 시각이 없는 한도(추가 사용량)의 본문.</summary>
    public static string AlertThresholdPassed(int percent) => Lang switch
    {
        "ko" => $"설정한 알림 기준 {percent}%를 넘었습니다",
        "zh" => $"已超过设定的 {percent}% 提醒线",
        "ja" => $"設定した通知ライン {percent}% を超えました",
        _ => $"Passed your {percent}% alert threshold"
    };

    public static string RateLimitTitle => Lang switch
    {
        "ko" => "Claude 사용 제한 발생",
        "zh" => "Claude 触发使用限制",
        "ja" => "Claude 利用制限が発生",
        _ => "Claude rate limited"
    };

    public static string RateLimitAlertBody => Lang switch
    {
        "ko" => "Claude Code 요청이 사용 제한에 걸렸습니다. 잠시 뒤 다시 시도하세요.",
        "zh" => "Claude Code 的请求触发了使用限制，请稍后再试。",
        "ja" => "Claude Code のリクエストが利用制限にかかりました。しばらくしてから再試行してください。",
        _ => "Claude Code hit a usage limit. Try again in a moment."
    };

    /// <summary>풀리는 시각을 아는 레이트 리밋 알림 본문(#265). reset: <see cref="AlertResetsAt"/> 문구.</summary>
    public static string RateLimitAlertBodyWithReset(string reset) => Lang switch
    {
        "ko" => $"Claude Code 요청이 사용 제한에 걸렸습니다 · {reset}",
        "zh" => $"Claude Code 的请求触发了使用限制 · {reset}",
        "ja" => $"Claude Code のリクエストが利用制限にかかりました · {reset}",
        _ => $"Claude Code hit a usage limit · {reset}"
    };

    public static string EarlyExhaustionAlertTitle => Lang switch
    {
        "ko" => "Claude 조기 소진 예상",
        "zh" => "Claude 可能提前耗尽",
        "ja" => "Claude 早期枯渇の見込み",
        _ => "Claude may run out early"
    };

    /// <summary>depletion·reset: "15:30" 또는 "11/21 15:30".</summary>
    public static string EarlyExhaustionAlertBody(string depletion, string reset) => Lang switch
    {
        "ko" => $"지금 속도면 {depletion}쯤 다 씁니다 · 초기화는 {reset}",
        "zh" => $"按当前速度约 {depletion} 用完 · {reset} 重置",
        "ja" => $"このペースだと {depletion} 頃に使い切ります · リセットは {reset}",
        _ => $"At this pace it runs out around {depletion} · resets at {reset}"
    };

    // Settings
    public static string Notifications => Lang switch
    {
        "ko" => "알림 설정",
        "zh" => "通知设置",
        "ja" => "通知設定",
        _ => "Notifications"
    };

    public static string NotificationsEnabled => Lang switch
    {
        "ko" => "알림 사용",
        "zh" => "启用通知",
        "ja" => "通知を有効にする",
        _ => "Enable notifications"
    };

    public static string NotifyRateLimit => Lang switch
    {
        "ko" => "실시간 사용 제한 알림",
        "zh" => "速率限制通知",
        "ja" => "レート制限通知",
        _ => "Rate limit alert"
    };

    public static string NotifyQuotaReset => Lang switch
    {
        "ko" => "할당량 초기화 시 알림",
        "zh" => "配额重置通知",
        "ja" => "クォータのリセット通知",
        _ => "Quota reset alert"
    };

    // agent 를 받는 이유: 초기화 알림이 Claude 문구로 고정돼 있어 Codex 초기화도 "Claude 할당량 초기화됨" 으로 발송됐다.
    public static string QuotaResetTitle(string agent) => Lang switch
    {
        "ko" => $"{agent} 할당량 초기화됨",
        "zh" => $"{agent} 配额已重置",
        "ja" => $"{agent} クォータがリセットされました",
        _ => $"{agent} Quota Reset"
    };

    public static string QuotaResetBody(string agent) => Lang switch
    {
        "ko" => $"이제 다시 {agent}를 사용할 수 있습니다!",
        "zh" => $"现在可以再次使用 {agent} 了！",
        "ja" => $"{agent} を再び使用できるようになりました！",
        _ => $"You can use {agent} again now!"
    };

    public static string NtfyTitle => Lang switch
    {
        "ko" => "ntfy 토픽 (앱 없이 받을 때)",
        "zh" => "ntfy 主题 (无应用时使用)",
        "ja" => "ntfy トピック (アプリなしで受け取る場合)",
        _ => "ntfy topic (without the app)"
    };

    public static string NtfyDownload => Lang switch
    {
        "ko" => "ntfy 앱 다운로드 (iOS · Android) →",
        "zh" => "下载 ntfy 应用（iOS · Android）→",
        "ja" => "ntfy アプリをダウンロード（iOS · Android）→",
        _ => "Download ntfy app (iOS · Android) →"
    };

    public static string NtfyTopic => Lang switch
    {
        "ko" => "토픽 이름",
        "zh" => "主题名称",
        "ja" => "トピック名",
        _ => "Topic name"
    };

    public static string NtfyPlaceholder => Lang switch
    {
        "ko" => "예: claude-usage-홍길동  (본인만 알 법한 이름 권장)",
        "zh" => "例: claude-usage-yourname（建议使用不易猜到的名称）",
        "ja" => "例: claude-usage-yourname（推測されにくい名前を推奨）",
        _ => "e.g. claude-usage-yourname  (use something unique)"
    };

    public static string NtfySecurityWarning => Lang switch
    {
        "ko" => "⚠️ 예측 불가능한 긴 이름(20자 이상)을 사용하세요. 짧거나 익숙한 이름은 제3자가 메시지를 보낼 수 있습니다.",
        "zh" => "⚠️ 请使用难以预测的长名称（20字以上）。短名称或常见名称可能被他人用来发送消息。",
        "ja" => "⚠️ 予測困難な長い名前（20文字以上）を使用してください。短い名前は第三者がメッセージを送る可能性があります。",
        _ => "⚠️ Use a long, unpredictable name (20+ chars). Short or guessable names can be used by others to send fake alerts."
    };

    public static string NtfyTopicTooShort => Lang switch
    {
        "ko" => "토픽 이름은 20자 이상이어야 합니다.",
        "zh" => "主题名称必须至少20个字。",
        "ja" => "トピック名は20文字以上にしてください。",
        _ => "Topic name must be at least 20 characters."
    };

    public static string NtfyTopicInvalidChars => Lang switch
    {
        "ko" => "토픽 이름에는 영문 소문자, 숫자, dash(-), underscore(_), @, 점(.)만 사용할 수 있습니다.",
        "zh" => "主题名称只能使用小写字母、数字、破折号(-)、下划线(_)、@和点(.)。",
        "ja" => "トピック名には小文字、数字、dash(-)、underscore(_)、@、点(.)のみ使用できます。",
        _ => "Topic name can only contain lowercase letters, numbers, dash(-), underscore(_), @, and dot(.)"
    };

    public static string NtfySendFromThisPc => Lang switch
    {
        "ko" => "이 PC에서 휴대폰 알림 보내기",
        "zh" => "从此电脑发送手机通知",
        "ja" => "このPCからスマホ通知を送る",
        _ => "Send phone alerts from this PC"
    };

    public static string NtfySendFromThisPcHint => Lang switch
    {
        "ko" => "휴대폰 앱 알림은 여러 PC가 보내도 한 번만 뜹니다. ntfy 토픽만 쓸 때는 같은 토픽을 쓰는 PC 중 한 대에서만 켜세요",
        "zh" => "手机应用通知即使多台电脑发送也只显示一次。仅使用 ntfy 主题时，请只在使用相同主题的一台电脑上开启",
        "ja" => "スマホアプリの通知は複数のPCが送っても1回だけ表示されます。ntfy トピックだけを使う場合は、同じトピックのPCのうち1台だけオンにしてください",
        _ => "Phone-app alerts show once even when several PCs send them. If you only use an ntfy topic, enable this on just one PC sharing it"
    };

    // v1.27.0 표시 옵션 토글
    public static string DisplayOptionsSection => Lang switch
    {
        "ko" => "표시 옵션",
        "zh" => "显示选项",
        "ja" => "表示オプション",
        _ => "Display options"
    };

    public static string ShowPlanBadge => Lang switch
    {
        "ko" => "구독 등급 배지 표시 (예: Claude Max 5x, ChatGPT Plus)",
        "zh" => "显示订阅等级徽章 (例: Claude Max 5x, ChatGPT Plus)",
        "ja" => "サブスクリプション等級バッジを表示 (例: Claude Max 5x, ChatGPT Plus)",
        _ => "Show subscription plan badge (e.g. Claude Max 5x, ChatGPT Plus)"
    };

    // #218 Claude 등급 배지 줄 뒤에 붙는 계정 이름·조직
    public static string ShowClaudeAccount => Lang switch
    {
        "ko" => "Claude 계정 이름·조직 표시",
        "zh" => "显示 Claude 账户名称和组织",
        "ja" => "Claude のアカウント名と組織を表示",
        _ => "Show Claude account name and organization"
    };

    public static string ShowClaudeAccountHint => Lang switch
    {
        "ko" => "Claude 클라이언트 왼쪽 아래와 같은 정보입니다. 조직은 팀·엔터프라이즈일 때만 보이고, 이메일은 보이지 않습니다.",
        "zh" => "与 Claude 客户端左下角显示的信息相同。仅团队或企业组织会显示组织名称，不显示邮箱。",
        "ja" => "Claude クライアント左下と同じ情報です。組織名はチーム・エンタープライズのときだけ表示し、メールアドレスは表示しません。",
        _ => "Same info as the bottom left of the Claude app. The organization shows only for Team or Enterprise, and your email is never shown."
    };

    // #145 세션 목록 툴팁의 세션 제목(첫 프롬프트)
    public static string ShowSessionTitles => Lang switch
    {
        "ko" => "세션 목록 툴팁에 첫 프롬프트(세션 제목) 표시",
        "zh" => "在会话列表提示中显示首条提示词（会话标题）",
        "ja" => "セッション一覧のツールチップに最初のプロンプト（セッション名）を表示",
        _ => "Show the first prompt (session title) in session list tooltips"
    };

    public static string ShowAbsoluteResetTime => Lang switch
    {
        "ko" => "리셋 라벨에 절대 시각 병기",
        "zh" => "在重置标签中并列显示具体时间",
        "ja" => "リセットラベルに絶対時刻を併記",
        _ => "Show absolute reset time alongside countdown"
    };

    public static string ShowAbsoluteResetTimeHint => Lang switch
    {
        "ko" => "예: \"1h 23m 후 리셋 (18:30)\"",
        "zh" => "示例: \"1h 23m 后重置 (18:30)\"",
        "ja" => "例: \"1h 23m 後にリセット (18:30)\"",
        _ => "e.g. \"resets in 1h 23m (18:30)\""
    };

    public static string AntigravityShowThirdPartyQuota => Lang switch
    {
        "ko" => "Antigravity 의 Claude·GPT 한도도 표시",
        "zh" => "同时显示 Antigravity 的 Claude 和 GPT 额度",
        "ja" => "Antigravity の Claude・GPT 上限も表示",
        _ => "Also show Antigravity's Claude and GPT limits"
    };

    public static string AntigravityShowThirdPartyQuotaHint => Lang switch
    {
        "ko" => "끄면 Gemini 한도만 보여주고, 트레이 숫자에서도 Claude·GPT 창을 뺍니다.",
        "zh" => "关闭时只显示 Gemini 额度，托盘数值也不计入 Claude 和 GPT 额度。",
        "ja" => "オフにすると Gemini の上限だけを表示し、トレイの数値からも Claude・GPT の枠を除きます。",
        _ => "When off, only Gemini limits are shown and the tray figure leaves out the Claude and GPT windows."
    };

    public static string KeepPopupAboveTaskbar => Lang switch
    {
        "ko" => "사용량 미니 패널 유지",
        "zh" => "保持用量迷你面板",
        "ja" => "使用量ミニパネルを維持",
        _ => "Keep the usage mini panel open"
    };

    public static string KeepPopupAboveTaskbarHint => Lang switch
    {
        "ko" => "포커스를 잃어도 닫히지 않고, 작업 표시줄 위에 사용량만 보여주는 반투명 패널로 유지합니다.",
        "zh" => "即使失去焦点也不会关闭，并保持在任务栏上方作为仅显示用量的半透明面板。",
        "ja" => "フォーカスを失っても閉じず、タスクバー上で使用量だけを表示する半透明パネルとして維持します。",
        _ => "Keeps the popup open and turns it into a slightly translucent usage-only mini panel above the taskbar."
    };

    public static string UsagePanelOpacity => Lang switch
    {
        "ko" => "미니 패널 투명도",
        "zh" => "迷你面板透明度",
        "ja" => "ミニパネルの透過率",
        _ => "Mini panel opacity"
    };

    public static string UsagePanelOpacityHint => Lang switch
    {
        "ko" => "값이 낮을수록 더 투명합니다.",
        "zh" => "数值越低越透明。",
        "ja" => "値が低いほど透過します。",
        _ => "Lower values make it more transparent."
    };

    public static string ThresholdsLabel => Lang switch
    {
        "ko" => "5시간 한도 임계값",
        "zh" => "5小时额度阈值",
        "ja" => "5時間枠の閾値",
        _ => "5-Hour window thresholds"
    };

    // Update
    public static string UpdateAvailable(string version) => Lang switch
    {
        "ko" => $"새 버전 {version} 업데이트",
        "zh" => $"新版本 {version} 可用",
        "ja" => $"新バージョン {version} が利用可能",
        _ => $"Update {version} available"
    };

    // Errors
    // 액세스 토큰 파일(.credentials.json 의 claudeAiOauth)이 없어 usage API 호출 전에 실패한 경우.
    // 데스크톱 앱만 쓰거나 새 PC라 CLI 로그인을 한 적 없는 환경에서 발생 — 재로그인이 유일한 해결책이라
    // 막연한 에러 대신 구체적 조치(터미널에서 claude 로그인)를 안내한다. 새로고침마다 자격 파일을 다시 읽으므로
    // 로그인 후 재시작은 필요 없다(#180 — 버튼으로 로그인하면 완료 즉시 갱신된다).
    public static string NoToken => Lang switch
    {
        "ko" => "액세스 토큰이 없습니다 — 터미널에서 claude auth login 으로 로그인하면 자동으로 갱신됩니다",
        "zh" => "未找到访问令牌 — 请在终端执行 claude auth login 登录，登录后会自动刷新",
        "ja" => "アクセストークンがありません — ターミナルで claude auth login を実行してログインすると自動的に更新されます",
        _ => "No access token — run `claude auth login` in a terminal to sign in; usage refreshes automatically"
    };

    /// <summary>만료된 로그인 토큰의 갱신이 토큰 서버에서 일시 제한(429)됐을 때의 안내(#177).</summary>
    public static string ClaudeTokenRefreshRateLimited(string time) => Lang switch
    {
        "ko" => $"로그인 토큰이 만료됐고 갱신이 일시 제한됐습니다 · {time} 이후 자동 재시도",
        "zh" => $"登录令牌已过期，刷新暂时受限 · {time} 后自动重试",
        "ja" => $"ログイントークンの有効期限が切れ、更新が一時的に制限されています · {time} 以降に自動再試行",
        _ => $"Login token expired and refresh is temporarily rate-limited · retrying after {time}"
    };

    /// <summary>만료된 로그인 토큰의 갱신이 그 밖의 이유로 실패했을 때의 안내(#177).</summary>
    public static string ClaudeTokenRefreshRetrying(string time) => Lang switch
    {
        "ko" => $"로그인 토큰이 만료됐고 갱신에 실패했습니다 · {time} 이후 자동 재시도",
        "zh" => $"登录令牌已过期，刷新失败 · {time} 后自动重试",
        "ja" => $"ログイントークンの有効期限が切れ、更新に失敗しました · {time} 以降に自動再試行",
        _ => $"Login token expired and refresh failed · retrying after {time}"
    };

    /// <summary>refresh 토큰이 거절(invalid_grant)돼 다시 로그인해야 할 때의 안내(#177).</summary>
    public static string ClaudeTokenRefreshRejected => Lang switch
    {
        "ko" => "로그인이 만료됐습니다 — 터미널에서 claude auth login 으로 다시 로그인하세요",
        "zh" => "登录已过期 — 请在终端执行 claude auth login 重新登录",
        "ja" => "ログインの有効期限が切れました — ターミナルで claude auth login を実行して再ログインしてください",
        _ => "Login expired — run `claude auth login` in a terminal to sign in again"
    };

    // 로그인 만료·토큰 없음 상태의 "터미널에서 로그인" 버튼과 그 터미널 안내(#180).
    public static string ClaudeLoginInTerminal => Lang switch
    {
        "ko" => "터미널에서 로그인",
        "zh" => "在终端中登录",
        "ja" => "ターミナルでログイン",
        _ => "Sign in via terminal"
    };

    public static string ClaudeInstallAndLogin => Lang switch
    {
        "ko" => "Claude Code 설치 후 로그인",
        "zh" => "安装 Claude Code 并登录",
        "ja" => "Claude Code をインストールしてログイン",
        _ => "Install Claude Code and sign in"
    };

    public static string ClaudeLoginInTerminalTooltip => Lang switch
    {
        "ko" => "새 터미널 창에서 claude auth login 을 실행합니다",
        "zh" => "在新的终端窗口中运行 claude auth login",
        "ja" => "新しいターミナルウィンドウで claude auth login を実行します",
        _ => "Runs `claude auth login` in a new terminal window"
    };

    public static string ClaudeInstallAndLoginTooltip => Lang switch
    {
        "ko" => "Claude Code CLI 가 없어 공식 설치 스크립트(claude.ai/install.ps1)로 설치한 뒤 claude auth login 을 실행합니다",
        "zh" => "未找到 Claude Code CLI — 将通过官方安装脚本 (claude.ai/install.ps1) 安装后运行 claude auth login",
        "ja" => "Claude Code CLI が見つからないため、公式インストールスクリプト (claude.ai/install.ps1) でインストールしてから claude auth login を実行します",
        _ => "Claude Code CLI not found — installs it with the official script (claude.ai/install.ps1), then runs `claude auth login`"
    };

    public static string ClaudeCliInstalling => Lang switch
    {
        "ko" => "Claude Code CLI 가 설치되어 있지 않아 공식 설치 스크립트(https://claude.ai/install.ps1)로 설치합니다. 다운로드 중에는 진행 표시가 없으니 잠시 기다려 주세요...",
        "zh" => "未安装 Claude Code CLI — 正在通过官方安装脚本 (https://claude.ai/install.ps1) 安装。下载期间不显示进度，请稍候...",
        "ja" => "Claude Code CLI がインストールされていないため、公式インストールスクリプト (https://claude.ai/install.ps1) でインストールします。ダウンロード中は進捗が表示されません。しばらくお待ちください...",
        _ => "Claude Code CLI is not installed — installing with the official script (https://claude.ai/install.ps1). No progress is shown while downloading; please wait..."
    };

    public static string ClaudeCliInstallFailed => Lang switch
    {
        "ko" => "Claude Code 설치에 실패했습니다. 위 메시지를 확인하세요 (도움말: https://code.claude.com/docs/en/troubleshoot-install)",
        "zh" => "Claude Code 安装失败。请查看上方信息 (帮助: https://code.claude.com/docs/en/troubleshoot-install)",
        "ja" => "Claude Code のインストールに失敗しました。上のメッセージを確認してください (ヘルプ: https://code.claude.com/docs/en/troubleshoot-install)",
        _ => "Claude Code installation failed. Check the messages above (help: https://code.claude.com/docs/en/troubleshoot-install)"
    };

    public static string ClaudeCliNotFoundAfterInstall => Lang switch
    {
        "ko" => "설치는 끝났지만 claude 실행 파일을 찾지 못했습니다. 새 터미널을 열어 claude auth login 을 실행하세요",
        "zh" => "安装已完成，但未找到 claude 可执行文件。请打开新的终端运行 claude auth login",
        "ja" => "インストールは完了しましたが claude の実行ファイルが見つかりません。新しいターミナルで claude auth login を実行してください",
        _ => "Installation finished but the claude executable was not found. Open a new terminal and run `claude auth login`"
    };

    public static string ClaudeLoginTerminalDone => Lang switch
    {
        "ko" => "로그인을 마쳤으면 이 창을 닫아도 됩니다. 사용량은 자동으로 갱신됩니다.",
        "zh" => "登录完成后即可关闭此窗口，用量会自动刷新。",
        "ja" => "ログインが完了したら、このウィンドウを閉じて構いません。使用量は自動的に更新されます。",
        _ => "Once you're signed in, you can close this window. Usage refreshes automatically."
    };

    public static string ClaudeLoginLaunchFailed(string error) => Lang switch
    {
        "ko" => $"터미널을 열지 못했습니다: {error}",
        "zh" => $"无法打开终端：{error}",
        "ja" => $"ターミナルを開けませんでした: {error}",
        _ => $"Couldn't open a terminal: {error}"
    };

    public static string RateLimited => Lang switch
    {
        "ko" => "일시적으로 사용량이 많아 제한되었습니다 — 잠시 후 갱신됩니다",
        "zh" => "已达到速率限制 — 稍后自动刷新",
        "ja" => "レート制限に達しました — まもなく自動更新",
        _ => "Rate limited — will auto-refresh shortly"
    };

    public static string RateLimitedUntil(string time) => Lang switch
    {
        "ko" => $"사용 제한 중 — {time} 이후 다시 가능",
        "zh" => $"API 受限中 — {time} 后重试",
        "ja" => $"API 制限中 — {time} 以降に再試行",
        _ => $"Rate limited — retry after {time}"
    };

    // 쿨다운 안내(에러 아님): 회색 톤으로 자동 재시도 시점만 부드럽게 알려준다
    public static string ApiCooldownNote(string time) => Lang switch
    {
        "ko" => $"API 응답 대기 중 — {time}에 자동 재시도",
        "zh" => $"等待 API 响应 — 将在 {time} 自动重试",
        "ja" => $"API 応答待ち — {time} に自動再試行",
        _ => $"Waiting for API — auto retry at {time}"
    };

    // 403 permission_error 안내: 토큰 스코프 부족이라 자동 회복 불가 — 사용자 액션 유도
    public static string ApiPermissionDeniedNote => Lang switch
    {
        "ko" => "이 계정의 OAuth 토큰에는 사용량 API 권한이 없습니다 — 5h/7d 게이지는 표시되지 않으며, 로컬 토큰 집계는 정상 동작합니다.",
        "zh" => "当前账号的 OAuth 令牌没有访问用量 API 的权限 — 无法显示 5h/7d 进度条，但本地用量统计仍正常工作。",
        "ja" => "このアカウントの OAuth トークンには使用量 API へのアクセス権限がありません — 5h/7d ゲージは表示されませんが、ローカル使用量集計は正常に動作します。",
        _ => "This account's OAuth token lacks permission for the usage API — 5h/7d gauges will not appear, but local token aggregation continues to work."
    };

    // 403 + "currently not allowed" 패턴: 일시적 차단 (신규 계정 검증/조직 OAuth API 미활성, 구독 결제 실패 — #372 실측)
    // — 영구 차단 아니라 24시간 내 자동 해소될 가능성 높다는 뉘앙스 전달
    public static string ApiOAuthNotAllowedNote => Lang switch
    {
        "ko" => "조직(Organization) OAuth API 가 아직 활성화되지 않았습니다 — 구독 결제가 확인되지 않았거나 신규 계정/플랜 검증 중일 수 있습니다. 결제를 고쳤다면 새로고침을 눌러 보세요. 24시간 후에도 동일하면 워크스페이스 설정 또는 Anthropic 지원 문의를 권장합니다. (로컬 토큰 집계는 정상)",
        "zh" => "组织 OAuth API 尚未激活 — 可能是订阅付款未确认，或新账号/订阅验证进行中。如已处理付款，请点击刷新。如 24 小时后仍未恢复，建议检查工作区设置或联系 Anthropic 支持。（本地用量统计正常）",
        "ja" => "組織の OAuth API が未有効化です — サブスクリプションの支払いが未確認か、新規アカウント/プラン認証中の可能性があります。支払いを修正した場合は更新ボタンを押してください。24時間経っても解消されない場合はワークスペース設定または Anthropic サポートへ。（ローカル使用量集計は正常）",
        _ => "OAuth API for this organization isn't active yet — the subscription payment may not have gone through, or a new-account or plan-verification gate is pending. If you fixed the payment, press refresh. If it persists past 24 hours, check workspace settings or contact Anthropic support. (Local token aggregation continues to work.)"
    };

    // 403 + "currently not allowed" 가 24h 이상 지속 — 신규 계정 유예 시간을 넘어섰으니
    // 자동 해소를 더는 기대하지 말고 명확히 사용자 액션을 유도한다.
    // {elapsedLabel} = 첫 감지 이후 경과 시간 라벨 (예: "27시간", "2일")
    public static string ApiOAuthNotAllowedEscalatedNote(string elapsedLabel) => Lang switch
    {
        "ko" => $"조직(Organization) OAuth API 미활성 상태가 {elapsedLabel}째 지속 중입니다 — claude.ai 에서 구독 결제 상태를, console.anthropic.com 에서 워크스페이스 설정을 확인하거나 Anthropic 지원에 문의하세요. (로컬 토큰 집계는 정상)",
        "zh" => $"组织 OAuth API 未激活已持续 {elapsedLabel} — 请在 claude.ai 检查订阅付款状态，在 console.anthropic.com 检查工作区设置，或联系 Anthropic 支持。（本地用量统计正常）",
        "ja" => $"組織 OAuth API 未有効化の状態が {elapsedLabel} 続いています — claude.ai でサブスクリプションの支払い状況を、console.anthropic.com でワークスペース設定を確認するか、Anthropic サポートへご連絡ください。（ローカル使用量集計は正常）",
        _ => $"Organization OAuth API has been inactive for {elapsedLabel} — check your subscription payment on claude.ai and your workspace settings at console.anthropic.com, or contact Anthropic support. (Local token aggregation continues to work.)"
    };

    // 경과 시간 라벨 — "27시간" / "2일" 식으로 자연스러운 단위
    public static string ElapsedDurationLabel(TimeSpan span)
    {
        var totalDays = (int)span.TotalDays;
        var totalHours = (int)span.TotalHours;
        if (totalDays >= 2)
        {
            return Lang switch
            {
                "ko" => $"{totalDays}일",
                "zh" => $"{totalDays}天",
                "ja" => $"{totalDays}日",
                _ => $"{totalDays} days"
            };
        }
        return Lang switch
        {
            "ko" => $"{totalHours}시간",
            "zh" => $"{totalHours}小时",
            "ja" => $"{totalHours}時間",
            _ => totalHours == 1 ? "1 hour" : $"{totalHours} hours"
        };
    }

    public static string HistoryTitleFor(string provider) => Lang switch
    {
        "ko" => $"{provider} {HistoryTitle}",
        "zh" => $"{provider} {HistoryTitle}",
        "ja" => $"{provider} {HistoryTitle}",
        _ => $"{provider} {HistoryTitle}"
    };

    public static string HistoryTitle => Lang switch
    {
        "ko" => "7일 사용 추이",
        "zh" => "7天使用趋势",
        "ja" => "7日間使用推移",
        _ => "7-Day Usage Trend"
    };

    public static string HourlyChartTitle => Lang switch
    {
        "ko" => "오늘 시간대별 사용량",
        "zh" => "今日各时段用量",
        "ja" => "本日時間帯別使用量",
        _ => "Today's Hourly Usage"
    };

    public static string TestNotification => Lang switch
    {
        "ko" => "알림 테스트",
        "zh" => "测试通知",
        "ja" => "通知テスト",
        _ => "Test notification"
    };

    public static string TestNotificationBody => Lang switch
    {
        "ko" => "알림이 정상적으로 작동하고 있어요!",
        "zh" => "通知工作正常！",
        "ja" => "通知が正常に動作しています！",
        _ => "Notifications are working correctly!"
    };

    public static string TestNotificationHint => Lang switch
    {
        "ko" => "Windows 토스트 + 휴대폰 앱(연결 시)·ntfy 토픽(설정 시) 동시 테스트",
        "zh" => "同时测试 Windows 通知 + 手机应用(已连接时)·ntfy 主题(已设置时)",
        "ja" => "Windows トースト + スマホアプリ(接続時)・ntfy トピック(設定時)を同時テスト",
        _ => "Tests Windows toast + phone app (if paired) + ntfy topic (if set)"
    };

    public static string TestNotificationSent => Lang switch
    {
        "ko" => "✓ 전송됨 (Windows + 스마트폰)",
        "zh" => "✓ 已发送（Windows + 手机）",
        "ja" => "✓ 送信済み（Windows + スマホ）",
        _ => "✓ Sent (Windows + phone)"
    };

    public static string TestNotificationSentNoNtfy => Lang switch
    {
        "ko" => "✓ Windows 알림 전송됨 (ntfy 미설정)",
        "zh" => "✓ Windows 通知已发送（未设置 ntfy）",
        "ja" => "✓ Windows 通知送信済み（ntfy 未設定）",
        _ => "✓ Windows toast sent (ntfy not configured)"
    };

    public static string TestNotificationSentNtfyDisabled => Lang switch
    {
        "ko" => "✓ Windows 알림 전송됨 (이 PC의 ntfy 발송 꺼짐)",
        "zh" => "✓ Windows 通知已发送（此电脑的 ntfy 发送已关闭）",
        "ja" => "✓ Windows 通知送信済み（このPCの ntfy 送信はオフ）",
        _ => "✓ Windows toast sent (ntfy sending is off on this PC)"
    };

    public static string TestNotificationFailedNtfy => Lang switch
    {
        "ko" => "⚠ Windows 알림 전송됨, ntfy 전송 실패",
        "zh" => "⚠ Windows 通知已发送，ntfy 发送失败",
        "ja" => "⚠ Windows 通知送信済み、ntfy 送信失敗",
        _ => "⚠ Windows toast sent, ntfy failed"
    };

    public static string NtfyTestSendFailed => Lang switch
    {
        "ko" => "ntfy 테스트 알림 전송에 실패했습니다.",
        "zh" => "ntfy 测试通知发送失败。",
        "ja" => "ntfy テスト通知の送信に失敗しました。",
        _ => "Failed to send ntfy test notification."
    };

    public static string StartWithWindows => Lang switch
    {
        "ko" => "Windows 시작 시 자동 실행",
        "zh" => "随 Windows 启动",
        "ja" => "Windows 起動時に自動起動",
        _ => "Start with Windows"
    };

    // 설치 파일 (#390)
    public static string PortableNotice => Lang switch
    {
        "ko" => "설치하지 않고 실행 중입니다. 설치 파일을 쓰면 본인만 바꿀 수 있는 폴더에 두고, Windows 앱 목록에서 제거할 수 있습니다.",
        "zh" => "当前未安装，直接运行。使用安装程序后，应用会放在只有您能修改的文件夹中，并可从 Windows 应用列表卸载。",
        "ja" => "インストールせずに実行中です。インストーラーを使うと、自分だけが変更できるフォルダーに置かれ、Windows のアプリ一覧から削除できます。",
        _ => "Running without being installed. The installer keeps the app in a folder only you can change and lets you remove it from the Windows app list."
    };

    public static string GetInstaller => Lang switch
    {
        "ko" => "설치 파일 받기",
        "zh" => "获取安装程序",
        "ja" => "インストーラーを入手",
        _ => "Get the installer"
    };

    public static string FirewallMovedTitle => Lang switch
    {
        "ko" => "휴대폰 연결용 방화벽 규칙을 다시 추가하세요",
        "zh" => "请重新添加手机连接的防火墙规则",
        "ja" => "スマートフォン接続用のファイアウォール規則を追加し直してください",
        _ => "Add the phone connection's firewall rules again"
    };

    public static string FirewallMovedBody => Lang switch
    {
        "ko" => "앱 위치가 바뀌어 예전 규칙이 맞지 않습니다. 설정 → 연결 → 휴대폰 연결 창에서 추가할 수 있습니다.",
        "zh" => "应用位置已更改，旧规则不再适用。可在 设置 → 连接 → 手机连接窗口中添加。",
        "ja" => "アプリの場所が変わり、以前の規則は使えません。設定 → 接続 → スマートフォン接続の画面で追加できます。",
        _ => "The app moved, so the old rules no longer apply. Add them in Settings → Connect → the phone connection window."
    };

    // Update dialog
    public static string UpdateDialogTitle => Lang switch
    {
        "ko" => "업데이트 사용 가능",
        "zh" => "有新版本可用",
        "ja" => "アップデートが利用可能",
        _ => "Update Available"
    };

    public static string WhatsNew => Lang switch
    {
        "ko" => "변경사항",
        "zh" => "更新内容",
        "ja" => "更新内容",
        _ => "What's New"
    };

    public static string UpdateNow => Lang switch
    {
        "ko" => "지금 업데이트",
        "zh" => "立即更新",
        "ja" => "今すぐ更新",
        _ => "Update Now"
    };

    public static string SkipThisVersion => Lang switch
    {
        "ko" => "이번 버전 건너뛰기",
        "zh" => "跳过此版本",
        "ja" => "このバージョンをスキップ",
        _ => "Skip This Version"
    };

    public static string Later => Lang switch
    {
        "ko" => "나중에",
        "zh" => "稍后",
        "ja" => "後で",
        _ => "Later"
    };

    public static string CheckUpdate => Lang switch
    {
        "ko" => "업데이트 확인",
        "zh" => "检查更新",
        "ja" => "アップデートを確認",
        _ => "Check for updates"
    };

    public static string CheckingUpdate => Lang switch
    {
        "ko" => "업데이트 확인 중...",
        "zh" => "检查更新中...",
        "ja" => "アップデートを確認中...",
        _ => "Checking for updates..."
    };

    public static string DownloadingUpdate => Lang switch
    {
        "ko" => "다운로드 중...",
        "zh" => "下载中...",
        "ja" => "ダウンロード中...",
        _ => "Downloading..."
    };

    public static string UpdateVerifying => Lang switch
    {
        "ko" => "서명 확인 중...",
        "zh" => "正在验证签名...",
        "ja" => "署名を確認中...",
        _ => "Verifying signature..."
    };

    public static string UpdateRestarting => Lang switch
    {
        "ko" => "다시 시작하는 중...",
        "zh" => "正在重新启动...",
        "ja" => "再起動中...",
        _ => "Restarting..."
    };

    public static string UpdateInstallerLaunchFailed => Lang switch
    {
        "ko" => "업데이트 설치 프로그램을 실행하지 못했습니다. 앱은 그대로 유지됩니다.",
        "zh" => "无法启动更新安装程序。应用保持不变。",
        "ja" => "アップデートのインストーラーを起動できませんでした。アプリはそのままです。",
        _ => "Could not start the update installer. The app was left unchanged."
    };

    public static string AlreadyUpToDate => Lang switch
    {
        "ko" => "✓ 최신버전",
        "zh" => "✓ 最新版",
        "ja" => "✓ 最新版",
        _ => "✓ Latest"
    };

    public static string UpdateCheckFailed => Lang switch
    {
        "ko" => "업데이트 확인 실패",
        "zh" => "检查失败",
        "ja" => "確認失敗",
        _ => "Check failed"
    };

    /// <summary>GitHub API 무인증 60/h rate limit 도달 — 사용자에게 재시도 시각과 직접 다운로드 옵션 안내.</summary>
    public static string UpdateCheckRateLimited(string retryAt) => Lang switch
    {
        "ko" => string.IsNullOrEmpty(retryAt)
            ? "GitHub API 한도 초과 — 잠시 후 재시도하거나 GitHub Releases 페이지에서 직접 받기"
            : $"GitHub API 한도 초과 ({retryAt}에 재시도 가능) — 또는 Releases 페이지에서 직접 받기",
        "zh" => string.IsNullOrEmpty(retryAt)
            ? "GitHub API 限额已用完 — 请稍后重试或前往 Releases 页面直接下载"
            : $"GitHub API 限额已用完（{retryAt} 后可重试）— 或前往 Releases 页面直接下载",
        "ja" => string.IsNullOrEmpty(retryAt)
            ? "GitHub API レート制限 — 後で再試行するか、Releases ページから直接ダウンロード"
            : $"GitHub API レート制限（{retryAt} 以降で再試行可）— または Releases ページから直接ダウンロード",
        _ => string.IsNullOrEmpty(retryAt)
            ? "GitHub API rate limit hit — retry later or download from the Releases page"
            : $"GitHub API rate limit (retry after {retryAt}) — or download from the Releases page"
    };

    /// <summary>네트워크 도달 불가 (DNS/연결 실패).</summary>
    public static string UpdateCheckNetworkError => Lang switch
    {
        "ko" => "네트워크 연결 실패 — 인터넷 연결을 확인해주세요",
        "zh" => "网络连接失败 — 请检查网络连接",
        "ja" => "ネットワーク接続失敗 — インターネット接続を確認してください",
        _ => "Network unreachable — please check your internet connection"
    };

    /// <summary>응답 지연 (15초 timeout).</summary>
    public static string UpdateCheckTimeout => Lang switch
    {
        "ko" => "GitHub 응답 지연 — 잠시 후 다시 시도해주세요",
        "zh" => "GitHub 响应超时 — 请稍后重试",
        "ja" => "GitHub の応答が遅延 — 後で再試行してください",
        _ => "GitHub timed out — please retry shortly"
    };

    /// <summary>그 외 GitHub API 에러 (5xx 등).</summary>
    public static string UpdateCheckApiError(int statusCode) => Lang switch
    {
        "ko" => $"GitHub API 오류 (HTTP {statusCode}) — Releases 페이지에서 직접 받기 권장",
        "zh" => $"GitHub API 错误 (HTTP {statusCode}) — 建议前往 Releases 页面直接下载",
        "ja" => $"GitHub API エラー (HTTP {statusCode}) — Releases ページから直接ダウンロード推奨",
        _ => $"GitHub API error (HTTP {statusCode}) — try downloading from the Releases page"
    };

    /// <summary>API 오류 발생 시 Releases 페이지 열기 제안 다이얼로그 본문.</summary>
    public static string UpdateCheckApiErrorDialogPrompt => Lang switch
    {
        "ko" => "버전 확인이 불가능합니다.\n\nReleases 페이지에서 직접 최신 버전을 다운로드할 수 있습니다.\n지금 Releases 페이지를 열겠습니까?",
        "zh" => "无法检查版本更新。\n\n您可以在 Releases 页面直接下载最新版本。\n是否立即打开 Releases 页面？",
        "ja" => "バージョン確認ができません。\n\nReleases ページから直接最新バージョンをダウンロードできます。\n今すぐ Releases ページを開きますか？",
        _ => "Unable to check for updates.\n\nYou can download the latest version directly from the Releases page.\nOpen the Releases page now?"
    };

    /// <summary>"Releases 페이지 열기" 액션 버튼 라벨.</summary>
    public static string OpenReleasesPage => Lang switch
    {
        "ko" => "Releases 페이지 열기 ↗",
        "zh" => "打开 Releases 页面 ↗",
        "ja" => "Releases ページを開く ↗",
        _ => "Open Releases page ↗"
    };

    /// <summary>업데이트 모달 최소화 버튼 툴팁 — 카운트다운은 최소화 상태에서도 계속 흐른다.</summary>
    public static string MinimizeWindow => Lang switch
    {
        "ko" => "최소화 (카운트다운은 계속됩니다)",
        "zh" => "最小化（倒计时继续）",
        "ja" => "最小化（カウントダウンは続きます）",
        _ => "Minimize (countdown keeps running)"
    };

    /// <summary>업데이트 모달의 자동 적용 카운트다운 — 남은 시간을 초 단위로 안내한다.</summary>
    public static string AutoUpdateCountdown(int seconds) => Lang switch
    {
        "ko" => $"{seconds}초 후 자동 업데이트",
        "zh" => $"{seconds} 秒后自动更新",
        "ja" => $"{seconds} 秒後に自動更新",
        _ => $"Auto-updating in {seconds}s"
    };

    // ===== 자동 업데이트 설정 (설정창 · 일반 탭) =====
    public static string AutoUpdateSection => Lang switch
    {
        "ko" => "자동 업데이트",
        "zh" => "自动更新",
        "ja" => "自動アップデート",
        _ => "Automatic updates"
    };

    public static string AutoUpdateEnabledLabel => Lang switch
    {
        "ko" => "새 버전을 자동으로 설치",
        "zh" => "自动安装新版本",
        "ja" => "新しいバージョンを自動でインストール",
        _ => "Install new versions automatically"
    };

    public static string AutoUpdateHelp => Lang switch
    {
        "ko" => "업데이트 창이 뜬 뒤 대기 시간이 지나면 자동으로 설치하고 앱을 다시 시작합니다. 그 전에 건너뛰기나 닫기를 누르면 취소됩니다.",
        "zh" => "更新窗口出现后，等待时间结束即自动安装并重启应用。在此之前点击跳过或关闭即可取消。",
        "ja" => "アップデート画面が表示されてから待機時間が過ぎると自動でインストールし、アプリを再起動します。それまでにスキップまたは閉じるを押せば中止されます。",
        _ => "Once the update window appears, the app installs and restarts itself when the wait time runs out. Press skip or close before then to cancel."
    };

    public static string AutoUpdateCountdownSettingLabel => Lang switch
    {
        "ko" => "자동 설치까지 대기",
        "zh" => "自动安装等待时间",
        "ja" => "自動インストールまでの待機時間",
        _ => "Wait before installing"
    };

    /// <summary>대기 시간 슬라이더의 현재 값 표시.</summary>
    public static string MinutesValue(int minutes) => Lang switch
    {
        "ko" => $"{minutes}분",
        "zh" => $"{minutes} 分钟",
        "ja" => $"{minutes} 分",
        _ => $"{minutes} min"
    };

    public static string SecondsValue(int seconds) => Lang switch
    {
        "ko" => $"{seconds}초",
        "zh" => $"{seconds} 秒",
        "ja" => $"{seconds} 秒",
        _ => $"{seconds}s"
    };

    /// <summary>
    /// 업데이트 서명이 없거나 맞지 않아 설치를 거부한 경우(#290). 검증 없이 설치하는 경로는 없다.
    /// </summary>
    public static string UpdateSignatureInvalid => Lang switch
    {
        "ko" => "업데이트 서명을 확인하지 못해 설치하지 않았습니다 (받은 파일은 지웠습니다)",
        "zh" => "无法验证更新签名，未安装（已删除下载的文件）",
        "ja" => "更新の署名を確認できなかったため、インストールしませんでした（ダウンロードしたファイルは削除しました）",
        _ => "Could not verify the update signature, so it was not installed (the download was deleted)"
    };

    /// <summary>
    /// 이전 자동 적용이 실패해 같은 버전으로 다시 시작된 경우 — 자동 재시도를 멈추고 수동 확인을 요구한다.
    /// </summary>
    public static string AutoUpdateRetryManual => Lang switch
    {
        "ko" => "지난 자동 업데이트가 완료되지 않았습니다 — 직접 실행해 주세요",
        "zh" => "上次自动更新未完成 — 请手动执行",
        "ja" => "前回の自動アップデートが完了しませんでした — 手動で実行してください",
        _ => "The last auto-update didn't complete — please run it manually"
    };

    /// <summary>업데이트 대화상자를 만지면 자동 설치 카운트다운을 멈춘다(#97) — 멈췄다는 안내.</summary>
    public static string AutoUpdateCountdownPaused => Lang switch
    {
        "ko" => "자동 설치를 멈췄습니다 — 준비되면 '지금 업데이트'를 누르세요",
        "zh" => "已暂停自动安装 — 准备好后请点击“立即更新”",
        "ja" => "自動インストールを止めました — 準備ができたら「今すぐ更新」を押してください",
        _ => "Auto-install paused — press Update now when you're ready"
    };

    /// <summary>업데이트 받기 진행 칸의 취소 버튼(#89).</summary>
    public static string UpdateCancelDownload => Lang switch
    {
        "ko" => "취소",
        "zh" => "取消",
        "ja" => "キャンセル",
        _ => "Cancel"
    };

    public static string UpdateCancelling => Lang switch
    {
        "ko" => "취소하는 중…",
        "zh" => "正在取消…",
        "ja" => "キャンセルしています…",
        _ => "Cancelling…"
    };

    /// <summary>사용자가 받기를 멈춘 뒤 대화상자에 남기는 문구(#89). 버튼이 다시 열려 그대로 다시 받을 수 있다.</summary>
    public static string UpdateCancelled => Lang switch
    {
        "ko" => "업데이트를 취소했습니다 (받던 파일은 지웠습니다)",
        "zh" => "已取消更新（已删除下载中的文件）",
        "ja" => "アップデートをキャンセルしました（ダウンロード中のファイルは削除しました）",
        _ => "Update cancelled (the partial download was deleted)"
    };

    /// <summary>푸터 버전 툴팁: 마지막 업데이트 확인 시각과 결과.</summary>
    public static string LastUpdateCheck(string when, string status) => Lang switch
    {
        "ko" => $"마지막 업데이트 확인: {when}\n{status}",
        "zh" => $"上次检查更新：{when}\n{status}",
        "ja" => $"最終アップデート確認: {when}\n{status}",
        _ => $"Last update check: {when}\n{status}"
    };

    /// <summary>푸터 버전 툴팁: 아직 한 번도 확인하지 못한 상태(시작 직후 또는 연속 실패).</summary>
    public static string UpdateCheckNotYetRun => Lang switch
    {
        "ko" => "아직 업데이트를 확인하지 못했습니다 — 클릭하면 지금 확인합니다",
        "zh" => "尚未检查更新 — 点击立即检查",
        "ja" => "まだアップデートを確認していません — クリックで今すぐ確認",
        _ => "Not checked yet — click to check now"
    };

    /// <summary>
    /// 릴리즈 노트에서 현재 언어 블록만 추출한다.
    /// <!-- ko -->...<!-- /ko --> 형식. 해당 언어 블록이 없으면 en 블록을 반환한다.
    /// </summary>
    public static string FilterReleaseNotes(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return raw;

        var section = ExtractLangBlock(raw, Lang);
        if (!string.IsNullOrWhiteSpace(section)) return section.Trim();

        var en = ExtractLangBlock(raw, "en");
        if (!string.IsNullOrWhiteSpace(en)) return en.Trim();

        return raw.Trim();
    }

    private static string ExtractLangBlock(string text, string lang)
    {
        var open  = $"<!-- {lang} -->";
        var close = $"<!-- /{lang} -->";
        var start = text.IndexOf(open, StringComparison.OrdinalIgnoreCase);
        if (start < 0) return "";
        start += open.Length;
        var end = text.IndexOf(close, start, StringComparison.OrdinalIgnoreCase);
        if (end < 0) return "";
        return text[start..end];
    }

    public static string DepletionAt(string time) => Lang switch
    {
        "ko" => $"이 속도면 {time}경 조기 소진",
        "zh" => $"按此速度 {time} 提前耗尽",
        "ja" => $"このペースなら {time} 頃に早期枯渇",
        _ => $"At this rate, depletes early ~{time}"
    };

    public static string CostEstimate(double usd) => Lang switch
    {
        "ko" => $"≈ ${usd:F3} (Sonnet 기준 참고값)",
        "zh" => $"≈ ${usd:F3}（Sonnet 参考价格）",
        "ja" => $"≈ ${usd:F3}（Sonnet 基準の参考値）",
        _ => $"≈ ${usd:F3} (Sonnet API reference)"
    };

    public static string ExtraUsageTitle => Lang switch
    {
        "ko" => "추가 구매 사용량",
        "zh" => "额外购买用量",
        "ja" => "追加購入使用量",
        _ => "Extra Usage"
    };

    public static string ExtraUsageExhausted => Lang switch
    {
        "ko" => "기본 사용량 소진 - 추가 사용량 모니터링 중",
        "zh" => "基本用量耗尽 - 监控额外用量中",
        "ja" => "基本使用量枯渇 - 追加使用量を監視中",
        _ => "Base quota exhausted - monitoring extra usage"
    };

    public static string ExtraCreditsLabel => Lang switch
    {
        "ko" => "추가 크레딧",
        "zh" => "额外积分",
        "ja" => "追加クレジット",
        _ => "Extra Credits"
    };

    public static string ExtraCredits(double used, double limit) => Lang switch
    {
        "ko" => $"{used:N0} / {limit:N0} 크레딧",
        "zh" => $"{used:N0} / {limit:N0} 积分",
        "ja" => $"{used:N0} / {limit:N0} クレジット",
        _ => $"{used:N0} / {limit:N0} credits"
    };

    public static string ExtraCreditsUsedOnly(double used) => Lang switch
    {
        "ko" => $"{used:N0} 크레딧 사용됨 (한도 미설정)",
        "zh" => $"已使用 {used:N0} 积分（未设限额）",
        "ja" => $"{used:N0} クレジット使用済み（上限未設定）",
        _ => $"{used:N0} credits used (no limit set)"
    };

    /// <summary>Claude 추가 사용 — 금액으로 온 사용액만 있고 한도가 없을 때(#351). 금액은 "$1.20" 처럼 이미 꾸며서 받는다.</summary>
    public static string ExtraSpendUsedOnly(string amount) => Lang switch
    {
        "ko" => $"{amount} 사용 (한도 미설정)",
        "zh" => $"已使用 {amount}（未设限额）",
        "ja" => $"{amount} 使用済み（上限未設定）",
        _ => $"{amount} used (no limit set)"
    };

    /// <summary>Claude 추가 사용이 꺼진 이유 — <c>disabled_reason: "out_of_credits"</c>(#351).</summary>
    public static string ExtraUsageOutOfCredits => Lang switch
    {
        "ko" => "크레딧 없음",
        "zh" => "积分不足",
        "ja" => "クレジットなし",
        _ => "No credits"
    };

    public static string ExtraUsageLimitReached => Lang switch
    {
        "ko" => "한도 도달",
        "zh" => "已达限额",
        "ja" => "上限到達",
        _ => "Limit reached"
    };

    public static string ExtraUsageOff => Lang switch
    {
        "ko" => "꺼짐",
        "zh" => "已关闭",
        "ja" => "オフ",
        _ => "Off"
    };

    /// <summary>Codex 섹션의 크레딧 잔액 줄 이름(#351) — <c>wham/usage</c> 의 <c>credits.balance</c>.</summary>
    public static string CodexCredits => Lang switch
    {
        "ko" => "Codex 크레딧",
        "zh" => "Codex 积分",
        "ja" => "Codex クレジット",
        _ => "Codex credits"
    };

    public static string CodexCreditsTip => Lang switch
    {
        "ko" => "ChatGPT 계정의 Codex 크레딧 잔액입니다. 요금제 한도를 다 쓴 뒤 크레딧이 있으면 이어서 사용할 수 있습니다.",
        "zh" => "ChatGPT 账户的 Codex 积分余额。用完套餐额度后，如有积分可继续使用。",
        "ja" => "ChatGPT アカウントの Codex クレジット残高です。プランの上限を使い切った後、クレジットがあれば引き続き使えます。",
        _ => "Codex credit balance of your ChatGPT account. When your plan limit runs out, remaining credits let you keep going."
    };

    /// <summary>크레딧 잔액 — 숫자는 이미 꾸며서 받는다("12.5").</summary>
    public static string CodexCreditsBalance(string balance) => Lang switch
    {
        "ko" => $"{balance} 크레딧",
        "zh" => $"{balance} 积分",
        "ja" => $"{balance} クレジット",
        _ => $"{balance} credits"
    };

    public static string CodexCreditsUnlimited => Lang switch
    {
        "ko" => "무제한",
        "zh" => "无限制",
        "ja" => "無制限",
        _ => "Unlimited"
    };

    // ===== Claude Console 프로모션 크레딧 (#354) =====

    /// <summary>Claude 섹션의 Console 크레딧 줄 이름.</summary>
    public static string ConsoleCredits => Lang switch
    {
        "ko" => "Console 크레딧",
        "zh" => "Console 积分",
        "ja" => "Console クレジット",
        _ => "Console credits"
    };

    public static string ConsoleCreditsTip => Lang switch
    {
        "ko" => "Claude Console(platform.claude.com)의 프로모션 크레딧입니다. Max 구독에 딸린 API 크레딧처럼 API·Agent SDK·배치·Playground 에서 쓰이며 만료일이 있습니다. 막대는 쓴 비율입니다.",
        "zh" => "Claude Console（platform.claude.com）的促销积分。例如 Max 订阅附带的 API 积分，可用于 API、Agent SDK、批处理和 Playground，有到期日。进度条表示已用比例。",
        "ja" => "Claude Console（platform.claude.com）のプロモーションクレジットです。Max サブスクリプションに付く API クレジットのように API・Agent SDK・バッチ・Playground で使え、有効期限があります。バーは使った割合です。",
        _ => "Promotional credits in Claude Console (platform.claude.com), such as the API credit that comes with Max. They apply to the API, Agent SDK, batch and Playground, and expire. The bar shows how much is used."
    };

    /// <summary>잔액·지급액 — 금액은 이미 꾸며서 받는다("$57.80").</summary>
    public static string ConsoleCreditsAmount(string remaining, string granted) => Lang switch
    {
        "ko" => $"{remaining} 남음 / {granted}",
        "zh" => $"剩余 {remaining} / {granted}",
        "ja" => $"残り {remaining} / {granted}",
        _ => $"{remaining} left / {granted}"
    };

    /// <summary>만료일 — 날짜는 이미 꾸며서 받는다("12-10").</summary>
    public static string ConsoleCreditsExpires(string date) => Lang switch
    {
        "ko" => $"{date} 만료",
        "zh" => $"{date} 到期",
        "ja" => $"{date} 失効",
        _ => $"expires {date}"
    };

    public static string ConsoleCreditsSignedOut => Lang switch
    {
        "ko" => "Console 로그인이 풀렸습니다",
        "zh" => "Console 登录已失效",
        "ja" => "Console のログインが切れました",
        _ => "Console sign-in expired"
    };

    public static string ConsoleCreditsReconnect => Lang switch
    {
        "ko" => "다시 연결",
        "zh" => "重新连接",
        "ja" => "再接続",
        _ => "Reconnect"
    };

    public static string ConsoleCreditsLoginTitle => Lang switch
    {
        "ko" => "Claude Console 크레딧 연결",
        "zh" => "连接 Claude Console 积分",
        "ja" => "Claude Console クレジットを接続",
        _ => "Connect Claude Console credits"
    };

    public static string ConsoleCreditsReadTimedOut => Lang switch
    {
        "ko" => "Console 응답이 늦어 크레딧을 읽지 못했습니다.",
        "zh" => "Console 响应超时，未能读取积分。",
        "ja" => "Console の応答が遅く、クレジットを読み取れませんでした。",
        _ => "Console did not respond in time."
    };

    public static string ConsoleCreditsReadFailed(string reason) => Lang switch
    {
        "ko" => $"Console 크레딧을 읽지 못했습니다({reason}).",
        "zh" => $"未能读取 Console 积分（{reason}）。",
        "ja" => $"Console クレジットを読み取れませんでした（{reason}）。",
        _ => $"Could not read Console credits ({reason})."
    };

    public static string ConsoleCreditsNoApiOrganization => Lang switch
    {
        "ko" => "이 계정에 API 조직이 없습니다. Console 에서 조직을 만든 계정으로 로그인하세요.",
        "zh" => "此账户没有 API 组织。请使用已在 Console 创建组织的账户登录。",
        "ja" => "このアカウントに API 組織がありません。Console で組織を作成したアカウントでログインしてください。",
        _ => "This account has no API organization. Sign in with the account that has a Console organization."
    };

    // ===== Console 키별 이번 달 비용 창 (#382) =====

    public static string ConsoleKeyCostsClickTip => Lang switch
    {
        "ko" => "눌러서 API 키별 이번 달 비용을 봅니다.",
        "zh" => "点击查看各 API 密钥本月费用。",
        "ja" => "クリックで API キー別の今月の費用を表示します。",
        _ => "Click to see this month's cost per API key."
    };

    public static string ConsoleKeyCostsTitle => Lang switch
    {
        "ko" => "이번 달 API 비용",
        "zh" => "本月 API 费用",
        "ja" => "今月の API 費用",
        _ => "API cost this month"
    };

    /// <summary>기간 — 날짜는 이미 꾸며서 받는다("12-01").</summary>
    public static string ConsoleKeyCostsPeriod(string start) => Lang switch
    {
        "ko" => $"API 키별 · {start}부터 (UTC)",
        "zh" => $"按 API 密钥 · 自 {start} 起 (UTC)",
        "ja" => $"API キー別 · {start} から (UTC)",
        _ => $"Per API key · since {start} (UTC)"
    };

    public static string ConsoleKeyCostsNote => Lang switch
    {
        "ko" => "Console 키 목록의 '비용'과 같은 값입니다. 크레딧 잔액에서 빠진 금액과는 다를 수 있고, 최근 사용은 몇 시간 늦게 반영됩니다.",
        "zh" => "与 Console 密钥列表中的“费用”相同。可能与积分余额中扣除的金额不同，最近的用量会延迟几个小时显示。",
        "ja" => "Console のキー一覧の「費用」と同じ値です。クレジット残高から引かれた額とは異なる場合があり、最近の利用は数時間遅れて反映されます。",
        _ => "Same as the Cost column in the Console key list. It may differ from what was deducted from your credit balance, and recent usage can take a few hours to appear."
    };

    public static string ConsoleKeyCostsLoading => Lang switch
    {
        "ko" => "불러오는 중…",
        "zh" => "加载中…",
        "ja" => "読み込み中…",
        _ => "Loading…"
    };

    public static string ConsoleKeyCostsEmpty => Lang switch
    {
        "ko" => "이번 달 사용 내역이 없습니다.",
        "zh" => "本月没有使用记录。",
        "ja" => "今月の利用はありません。",
        _ => "No usage this month."
    };

    public static string ConsoleKeyCostsTotal => Lang switch
    {
        "ko" => "합계",
        "zh" => "合计",
        "ja" => "合計",
        _ => "Total"
    };

    public static string ConsoleKeyCostsRequests(long count) => Lang switch
    {
        "ko" => $"요청 {count:N0}회",
        "zh" => $"{count:N0} 次请求",
        "ja" => $"リクエスト {count:N0} 回",
        _ => count == 1 ? "1 request" : $"{count:N0} requests"
    };

    /// <summary>집계 시각 — 시각은 이미 꾸며서 받는다("13:54").</summary>
    public static string ConsoleKeyCostsUpdated(string time) => Lang switch
    {
        "ko" => $"{time} 집계",
        "zh" => $"统计于 {time}",
        "ja" => $"{time} 集計",
        _ => $"as of {time}"
    };

    public static string ConsoleKeyCostsUnassigned => Lang switch
    {
        "ko" => "키에 묶이지 않은 비용",
        "zh" => "未关联密钥的费用",
        "ja" => "キーに紐づかない費用",
        _ => "Not tied to a key"
    };

    public static string ConsoleKeyCostsOpenConsole => Lang switch
    {
        "ko" => "Console 에서 보기",
        "zh" => "在 Console 中查看",
        "ja" => "Console で見る",
        _ => "Open in Console"
    };

    public static string ConsoleKeyCostsReadFailed(string reason) => Lang switch
    {
        "ko" => $"키별 비용을 읽지 못했습니다({reason}).",
        "zh" => $"未能读取各密钥费用（{reason}）。",
        "ja" => $"キー別の費用を読み取れませんでした（{reason}）。",
        _ => $"Could not read per-key costs ({reason})."
    };

    /// <summary>로그인은 유효한데 비용 요청만 거절됨(#384) — Console 이 요청 형식(버전 헤더)을 바꾼 것으로 본다.</summary>
    public static string ConsoleKeyCostsRequestOutdated => Lang switch
    {
        "ko" => "Console 의 비용 조회 방식이 바뀐 것 같습니다. 이 앱에 새 버전이 있는지 확인하고, 그동안은 'Console 에서 보기'를 이용하세요.",
        "zh" => "Console 的费用查询方式似乎已更改。请检查本应用是否有新版本，在此之前请使用“在 Console 中查看”。",
        "ja" => "Console の費用取得方法が変わったようです。このアプリの新しいバージョンを確認し、それまでは「Console で見る」をご利用ください。",
        _ => "Console seems to have changed how costs are requested. Check for a new version of this app; until then, use \"Open in Console\"."
    };

    /// <summary>키가 많아 나뉜 응답의 뒤쪽을 다 읽지 못함(#384).</summary>
    public static string ConsoleKeyCostsIncomplete => Lang switch
    {
        "ko" => "일부 키의 비용을 불러오지 못했습니다. 합계가 실제보다 적을 수 있습니다.",
        "zh" => "部分密钥的费用未能加载，合计可能低于实际金额。",
        "ja" => "一部のキーの費用を読み込めませんでした。合計は実際より少ない場合があります。",
        _ => "Some keys' costs could not be loaded. The total may be lower than the actual amount."
    };

    public static string ConsoleCreditsSection => Lang switch
    {
        "ko" => "Claude Console 크레딧",
        "zh" => "Claude Console 积分",
        "ja" => "Claude Console クレジット",
        _ => "Claude Console credits"
    };

    public static string ConsoleCreditsHint => Lang switch
    {
        "ko" => "Max 구독에 딸린 API 크레딧 같은 Console 프로모션 크레딧을 Claude 섹션에 보여 줍니다. Claude Code 로그인으로는 읽을 수 없어 앱 전용 창에서 Console 에 한 번 로그인합니다(브라우저 쿠키는 읽지 않습니다). Google 로그인이 막히면 이메일로 로그인하세요.",
        "zh" => "在 Claude 区域显示 Console 促销积分（例如 Max 订阅附带的 API 积分）。Claude Code 登录无法读取，需要在应用专用窗口中登录一次 Console（不读取浏览器 Cookie）。若 Google 登录被阻止，请使用邮箱登录。",
        "ja" => "Max サブスクリプションに付く API クレジットなど、Console のプロモーションクレジットを Claude セクションに表示します。Claude Code のログインでは読めないため、アプリ専用ウィンドウで Console に一度ログインします（ブラウザーの Cookie は読みません）。Google ログインがブロックされたらメールでログインしてください。",
        _ => "Shows Console promotional credits, such as the API credit that comes with Max, in the Claude section. Claude Code sign-in cannot read them, so you sign in to Console once in an app-only window (browser cookies are not read). If Google sign-in is blocked, use email."
    };

    public static string ConsoleConnect => Lang switch
    {
        "ko" => "Console 연결",
        "zh" => "连接 Console",
        "ja" => "Console を接続",
        _ => "Connect Console"
    };

    public static string ConsoleConnecting => Lang switch
    {
        "ko" => "열린 창에서 로그인하세요…",
        "zh" => "请在打开的窗口中登录…",
        "ja" => "開いたウィンドウでログインしてください…",
        _ => "Sign in in the window that opened…"
    };

    public static string ConsoleDisconnect => Lang switch
    {
        "ko" => "연결 해제",
        "zh" => "断开连接",
        "ja" => "接続解除",
        _ => "Disconnect"
    };

    public static string ConsoleNotConnected => Lang switch
    {
        "ko" => "연결 안 됨",
        "zh" => "未连接",
        "ja" => "未接続",
        _ => "Not connected"
    };

    public static string ConsoleConnected => Lang switch
    {
        "ko" => "연결됨",
        "zh" => "已连接",
        "ja" => "接続済み",
        _ => "Connected"
    };

    public static string ConsoleConnectCancelled => Lang switch
    {
        "ko" => "로그인을 마치지 못했습니다. 다시 시도하세요.",
        "zh" => "未完成登录，请重试。",
        "ja" => "ログインが完了しませんでした。もう一度お試しください。",
        _ => "Sign-in was not completed. Try again."
    };

    // ===== 크레딧 줄 표시 옵션 (#354) =====

    public static string ShowCredits => Lang switch
    {
        "ko" => "크레딧 표시",
        "zh" => "显示积分",
        "ja" => "クレジットを表示",
        _ => "Show credits"
    };

    public static string ShowCreditsHint => Lang switch
    {
        "ko" => "체크를 끈 크레딧 줄은 팝업에서 숨깁니다. Antigravity 크레딧은 0 이면 켜 두어도 숨기고, 추가 사용 전용 모드의 Claude 추가 크레딧은 주 게이지라 숨기지 않습니다.",
        "zh" => "取消勾选的积分行将在弹窗中隐藏。Antigravity 积分为 0 时即使勾选也会隐藏；仅额外用量模式下的 Claude 额外积分是主仪表，不会隐藏。",
        "ja" => "チェックを外したクレジット行はポップアップで隠します。Antigravity クレジットは 0 ならオンでも隠し、追加利用専用モードの Claude 追加クレジットはメインゲージなので隠しません。",
        _ => "Unchecked credit rows are hidden in the popup. Antigravity credits also stay hidden at 0, and Claude extra credits stay visible in extra-only mode, where they are the main gauge."
    };

    public static string ShowClaudeExtraCredits => Lang switch
    {
        "ko" => "Claude 추가 크레딧",
        "zh" => "Claude 额外积分",
        "ja" => "Claude 追加クレジット",
        _ => "Claude extra credits"
    };

    public static string ShowAntigravityCredits => Lang switch
    {
        "ko" => "Antigravity AI 크레딧",
        "zh" => "Antigravity AI 积分",
        "ja" => "Antigravity AI クレジット",
        _ => "Antigravity AI credits"
    };

    // Chart toggle labels
    public static string SevenDayToggle => Lang switch
    {
        "ko" => "7일",
        "zh" => "7天",
        "ja" => "7日",
        _ => "7d"
    };

    public static string TodayToggle => Lang switch
    {
        "ko" => "오늘",
        "zh" => "今日",
        "ja" => "今日",
        _ => "Today"
    };

    public static string ExportCsvTooltip => Lang switch
    {
        "ko" => "CSV로 내보내기",
        "zh" => "导出为 CSV",
        "ja" => "CSV に書き出す",
        _ => "Export to CSV"
    };

    public static string Disclaimer => Lang switch
    {
        "ko" => "이 앱은 참고용 도구입니다. 표시되는 수치는 공식 수치와 다를 수 있으며, 요금·과금 관련 문제에 대해 개발자는 책임을 지지 않습니다. 정확한 사용량은 Anthropic 공식 콘솔에서 확인하세요.",
        "zh" => "本应用仅供参考。显示数值可能与官方数据不同，开发者不对任何计费问题承担责任。请通过 Anthropic 官方控制台确认准确用量。",
        "ja" => "このアプリは参考ツールです。表示される数値は公式データと異なる場合があります。料金関連の問題について開発者は責任を負いません。正確な使用量は Anthropic の公式コンソールで確認してください。",
        _ => "This app is a reference tool only. Displayed values may differ from official figures. The developer is not liable for any billing issues. Please verify accurate usage on the official Anthropic console."
    };

    public static string GenericDisclaimer => Lang switch
    {
        "ko" => "이 앱은 참고용 도구입니다. 표시되는 수치는 로컬 로그 또는 제공된 quota 개념을 바탕으로 계산될 수 있으며, 공식 수치와 다를 수 있습니다.",
        "zh" => "本应用仅供参考。显示数值可能基于本地日志或提供的配额概念计算，可能与官方数据不同。",
        "ja" => "このアプリは参考ツールです。表示値はローカルログや公開されたクォータ概念を元に計算される場合があり、公式データと異なることがあります。",
        _ => "This app is a reference tool only. Displayed values may be derived from local logs or published quota concepts and may differ from official figures."
    };

    public static string CodexSourceNotFound => Lang switch
    {
        "ko" => "Codex 로컬 세션 폴더를 찾지 못했습니다.",
        "zh" => "未找到 Codex 本地会话文件夹。",
        "ja" => "Codex のローカルセッションフォルダが見つかりません。",
        _ => "Codex local session folder was not found."
    };

    public static string CodexNoUsageToday => Lang switch
    {
        "ko" => "오늘 Codex 사용 기록이 아직 없습니다.",
        "zh" => "今天还没有 Codex 使用记录。",
        "ja" => "本日の Codex 使用記録はまだありません。",
        _ => "No Codex usage has been recorded today yet."
    };

    public static string CodexLoading => Lang switch
    {
        "ko" => "Codex 세션 데이터를 불러오는 중…",
        "zh" => "正在加载 Codex 会话数据…",
        "ja" => "Codex セッションデータを読み込み中…",
        _ => "Loading Codex session data…"
    };

    // 서버가 이 PC 의 Codex 로그인 토큰을 거부했을 때의 안내(#198). 게이지 출처는 단정하지 않는다 — 로컬 로그일 수도,
    // 동기화로 받은 다른 PC 값일 수도 있다. 그동안 값이 최신이 아닐 수 있고 모델별 추가 한도(Spark 등)는 공식 조회에서만
    // 온다. 앱은 토큰을 갱신하지 않으므로 사용자가 할 수 있는 조치(Codex 실행 → 자동 갱신, 안 되면 다시 로그인)를 알린다.
    public static string CodexSignInExpiredNotice => Lang switch
    {
        "ko" => "이 PC 의 Codex 로그인이 만료됐습니다. Codex 를 실행하거나 다시 로그인하세요(그동안 사용량이 최신이 아니거나 모델별 추가 한도가 빠질 수 있습니다).",
        "zh" => "此电脑上的 Codex 登录已过期。请运行 Codex 或重新登录（在此之前，用量可能不是最新的，也可能缺少按模型的额外限额）。",
        "ja" => "この PC の Codex ログインの有効期限が切れています。Codex を起動するか再ログインしてください（それまでは使用量が最新でなかったり、モデル別の追加制限が表示されなかったりすることがあります）。",
        _ => "This PC's Codex sign-in has expired. Run Codex or sign in again (until then, usage may be out of date and per-model extra limits may be missing)."
    };

    public static string ClaudeNoUsageToday => Lang switch
    {
        "ko" => "오늘 사용 기록이 아직 없습니다.",
        "zh" => "今天还没有使用记录。",
        "ja" => "本日の使用記録はまだありません。",
        _ => "No usage has been recorded today yet."
    };

    public static string TrayStatusClaude(double percent) => Lang switch
    {
        "ko" => $"Claude {percent:P0}",
        _ => $"Claude {percent:P0}"
    };

    public static string TrayStatusCodex(double percent, string? dataSource) => Lang switch
    {
        "ko" => dataSource == CodexUsageMonitor.DirectApiSource ? $"Codex {percent:P0}" : $"Codex {percent:P0} (Log)",
        _ => dataSource == CodexUsageMonitor.DirectApiSource ? $"Codex {percent:P0}" : $"Codex {percent:P0} (Log)"
    };

    // 할당량을 아직 받지 못했을 때 "Antigravity 0%" 라고 쓰면 여유가 100% 라는 뜻으로 읽힌다.
    // 제품명·퍼센트만으로 이뤄져 Claude 처럼 언어별로 다르게 쓸 문구가 없다.
    public static string TrayStatusAntigravity(double percent, bool hasData) =>
        hasData ? $"Antigravity {percent:P0}" : $"Antigravity {QuotaUnknownMark}";

    public static string TrayStatusOpenCode(int requests, long inputTokens, long outputTokens) => Lang switch
    {
        "ko" => requests > 0 ? $"OpenCode {requests}회 · {FormatTokenShort(inputTokens + outputTokens)}" : "OpenCode",
        _ => requests > 0 ? $"OpenCode {requests} req · {FormatTokenShort(inputTokens + outputTokens)}" : "OpenCode"
    };

    public static string OpenCodeUsageTitle => Lang switch
    {
        "ko" => "OpenCode 사용량",
        "zh" => "OpenCode 用量",
        "ja" => "OpenCode 使用量",
        _ => "OpenCode Usage"
    };

    public static string ProviderOpenCode => "OpenCode";

    public static string ProviderOpenCodeNote => Lang switch
    {
        "ko" => "OpenCode 로컬 DB에서 읽음 · 공식 콘솔과 다를 수 있음",
        "zh" => "从 OpenCode 本地数据库读取 · 可能与官方控制台不同",
        "ja" => "OpenCode ローカル DB から読み込み · 公式コンソールと異なる場合があります",
        _ => "Read from the OpenCode local database · may differ from the official console"
    };

    public static string ProviderOpenCodeWebNote => Lang switch
    {
        "ko" => "게이지는 OpenCode 공식 콘솔 · 토큰은 로컬 DB 기준",
        "zh" => "仪表来自 OpenCode 官方控制台 · 令牌来自本地数据库",
        "ja" => "ゲージは OpenCode 公式コンソール · トークンはローカル DB 基準",
        _ => "Gauges from the OpenCode console · tokens from the local database"
    };

    public static string OpenCodeOfficialQuota => Lang switch
    {
        "ko" => "OpenCode Go 실제 할당량",
        "zh" => "OpenCode Go 实际配额",
        "ja" => "OpenCode Go の実際の割り当て",
        _ => "OpenCode Go actual quota"
    };

    public static string OpenCodeRollingUsage => Lang switch { "ko" => "롤링 사용량", "zh" => "滚动用量", "ja" => "ローリング使用量", _ => "Rolling usage" };
    public static string OpenCodeWeeklyUsage => Lang switch { "ko" => "주간 사용량", "zh" => "每周用量", "ja" => "週間使用量", _ => "Weekly usage" };
    public static string OpenCodeMonthlyUsage => Lang switch { "ko" => "월간 사용량", "zh" => "每月用量", "ja" => "月間使用量", _ => "Monthly usage" };
    public static string OpenCodeConnectWeb => Lang switch { "ko" => "OpenCode 로그인", "zh" => "登录 OpenCode", "ja" => "OpenCode にログイン", _ => "Sign in to OpenCode" };
    public static string OpenCodeConnectingWeb => Lang switch { "ko" => "로그인 확인 중…", "zh" => "正在检查登录…", "ja" => "ログインを確認中…", _ => "Checking sign-in…" };
    public static string OpenCodeWebLoginTitle => Lang switch { "ko" => "OpenCode 사용량 연결", "zh" => "连接 OpenCode 用量", "ja" => "OpenCode 使用量を接続", _ => "Connect OpenCode usage" };
    /// <summary>설정 > 트레이의 OpenCode 웹 연결 안내(#118).</summary>
    public static string OpenCodeWebSettingsHint => Lang switch
    {
        "ko" => "OpenCode Go 할당량을 앱 전용 창에서 로그인해 읽습니다(브라우저 쿠키는 읽지 않습니다). Go 할당량이 있는 작업공간은 자동으로 찾습니다. 다른 계정으로 바꾸려면 연결을 해제한 뒤 다시 로그인하세요.",
        "zh" => "在应用专用窗口中登录以读取 OpenCode Go 配额（不读取浏览器 Cookie）。会自动查找有 Go 配额的工作区。要切换账户，请断开连接后重新登录。",
        "ja" => "アプリ専用ウィンドウでログインして OpenCode Go の使用枠を読み取ります（ブラウザーの Cookie は読みません）。Go の使用枠があるワークスペースは自動で探します。別のアカウントに切り替えるには、接続を解除してから再度ログインしてください。",
        _ => "Reads your OpenCode Go quota by signing in through an app-only window (browser cookies are not read). The workspace with a Go quota is found automatically. To switch accounts, disconnect and sign in again."
    };
    public static string OpenCodeWebLoginCancelled => Lang switch
    {
        "ko" => "OpenCode 로그인이 완료되지 않았습니다.",
        "zh" => "OpenCode 登录未完成。",
        "ja" => "OpenCode のログインが完了していません。",
        _ => "OpenCode sign-in was not completed."
    };

    /// <summary>
    /// 로그인이 풀린 게 아니라 이번 확인만 실패한 상태.
    /// 부팅 직후 네트워크가 늦게 올라오는 경우가 대표적이라 로그인 버튼 대신 이 안내를 보여준다.
    /// </summary>
    public static string OpenCodeQuotaUnavailable => Lang switch
    {
        "ko" => "공식 할당량을 잠시 못 읽었습니다 · 곧 다시 시도",
        "zh" => "暂时无法读取官方配额 · 稍后重试",
        "ja" => "公式割り当てを一時的に取得できません · まもなく再試行",
        _ => "Couldn't read the official quota right now · retrying soon"
    };

    public static string OpenCodeWebNavigationFailed(string detail) => Lang switch
    {
        "ko" => $"OpenCode 페이지를 열지 못했습니다 ({detail})",
        "zh" => $"无法打开 OpenCode 页面（{detail}）",
        "ja" => $"OpenCode ページを開けませんでした（{detail}）",
        _ => $"Could not open the OpenCode page ({detail})"
    };

    public static string OpenCodeWebNavigationTimedOut => Lang switch
    {
        "ko" => "OpenCode 페이지 응답이 없어 시간이 초과됐습니다.",
        "zh" => "OpenCode 页面无响应，已超时。",
        "ja" => "OpenCode ページの応答がなくタイムアウトしました。",
        _ => "The OpenCode page did not respond in time."
    };

    public static string OpenCodeWebQuotaNotFound(string detail) => Lang switch
    {
        "ko" => $"OpenCode 페이지에서 할당량을 찾지 못했습니다 ({detail})",
        "zh" => $"未能在 OpenCode 页面中找到配额（{detail}）",
        "ja" => $"OpenCode ページで割り当てを見つけられませんでした（{detail}）",
        _ => $"Could not find the quota on the OpenCode page ({detail})"
    };

    /// <summary>콘솔에 로그인은 됐지만 Go 할당량이 있는 작업공간이 없다(미구독·일시정지·결제 대기).</summary>
    public static string OpenCodeWebNoGoQuota => Lang switch
    {
        "ko" => "OpenCode 콘솔에서 Go 할당량을 찾지 못했습니다 — Go 를 구독한 계정으로 로그인하세요",
        "zh" => "未在 OpenCode 控制台中找到 Go 配额 — 请使用订阅了 Go 的账户登录",
        "ja" => "OpenCode コンソールで Go の割り当てが見つかりませんでした — Go を購読しているアカウントでログインしてください",
        _ => "No OpenCode Go quota found in the console — sign in with the account that subscribes to Go"
    };

    /// <summary>Go 구독은 있지만 지금 할당량을 못 쓰는 이유(<c>access: null</c>) — 콘솔 Go 카드의 안내와 같은 뜻.</summary>
    public static string OpenCodeGoInactive(OpenCodeGoSubscriptionStatus reason) => reason switch
    {
        OpenCodeGoSubscriptionStatus.ApprovalNeeded => Lang switch
        {
            "ko" => "OpenCode Go 결제 승인 대기 — 은행에서 갱신 결제를 승인해야 계속 쓸 수 있습니다",
            "zh" => "OpenCode Go 正在等待付款批准 — 需在银行批准续订付款后才能继续使用",
            "ja" => "OpenCode Go は支払いの承認待ちです — 銀行で更新の支払いを承認すると引き続き使えます",
            _ => "OpenCode Go is waiting for payment approval — approve the renewal payment with your bank to continue"
        },
        OpenCodeGoSubscriptionStatus.RenewalProcessing => Lang switch
        {
            "ko" => "OpenCode Go 갱신 결제 처리 중 — 결제가 끝나는 대로 다시 쓸 수 있습니다",
            "zh" => "OpenCode Go 续订付款处理中 — 付款完成后即可恢复使用",
            "ja" => "OpenCode Go の更新支払いを処理中 — 支払いが完了しだい再開します",
            _ => "OpenCode Go renewal is processing — Go resumes as soon as the payment completes"
        },
        OpenCodeGoSubscriptionStatus.ReauthorizationNeeded => Lang switch
        {
            "ko" => "OpenCode Go 재승인 필요 — 결제 승인이 필요해 구독이 만료됐습니다. 콘솔의 Go 에서 다시 활성화하세요",
            "zh" => "OpenCode Go 需要重新授权 — 因需要付款授权，订阅已过期。请在控制台的 Go 页面重新激活",
            "ja" => "OpenCode Go の再承認が必要です — 支払いの承認が必要なため購読が期限切れになりました。コンソールの Go から再開してください",
            _ => "OpenCode Go needs reauthorization — the subscription expired because payment authorization is required. Reactivate it from Go in the console"
        },
        OpenCodeGoSubscriptionStatus.Paused => Lang switch
        {
            "ko" => "OpenCode Go 일시정지 — 갱신 결제가 성공하면 다시 쓸 수 있습니다",
            "zh" => "OpenCode Go 已暂停 — 续订付款成功后即可恢复",
            "ja" => "OpenCode Go は一時停止中です — 更新の支払いが成功すると再開します",
            _ => "OpenCode Go is paused — it resumes once the renewal payment succeeds"
        },
        _ => OpenCodeWebNoGoQuota
    };

    /// <summary>할당량을 쓸 수 있는 동안의 구독 상태 한 줄. 정상 갱신이면 빈 문자열이라 줄이 숨는다.</summary>
    public static string OpenCodeGoSubscription(OpenCodeGoSubscriptionStatus status, string date) => status switch
    {
        OpenCodeGoSubscriptionStatus.PaymentFailed => Lang switch
        {
            "ko" => "Go 갱신 결제 실패 — 결제 수단을 확인하세요",
            "zh" => "Go 续订付款失败 — 请检查付款方式",
            "ja" => "Go の更新支払いに失敗しました — 支払い方法を確認してください",
            _ => "Go renewal payment failed — check your payment method"
        },
        OpenCodeGoSubscriptionStatus.ActionNeeded => Lang switch
        {
            "ko" => "Go 갱신에 결제 조치 필요 — 그때까지는 계속 쓸 수 있습니다",
            "zh" => "Go 续订需要处理付款 — 在此之前可继续使用",
            "ja" => "Go の更新に支払いの対応が必要です — それまでは引き続き使えます",
            _ => "Go renewal needs payment action — access continues until then"
        },
        OpenCodeGoSubscriptionStatus.Ends => Lang switch
        {
            "ko" => $"Go 구독 {date} 종료",
            "zh" => $"Go 订阅将于 {date} 结束",
            "ja" => $"Go の購読は {date} に終了します",
            _ => $"Go subscription ends {date}"
        },
        OpenCodeGoSubscriptionStatus.SwitchesToGo => Lang switch
        {
            "ko" => $"{date} 부터 Go Plus 에서 Go 로 전환",
            "zh" => $"{date} 起从 Go Plus 切换为 Go",
            "ja" => $"{date} から Go Plus が Go に切り替わります",
            _ => $"Switches from Go Plus to Go on {date}"
        },
        _ => ""
    };

    public static string OpenCodeRollingWindow => Lang switch { "ko" => "롤링", "zh" => "滚动", "ja" => "ローリング", _ => "Rolling" };
    public static string OpenCodeWeeklyWindow => Lang switch { "ko" => "주간", "zh" => "每周", "ja" => "週間", _ => "Weekly" };
    public static string OpenCodeMonthlyWindow => Lang switch { "ko" => "월간", "zh" => "每月", "ja" => "月間", _ => "Monthly" };

    /// <summary>"주간 한도 도달 · 2d 3h 후 재개" — 콘솔의 한도 도달 배너와 같은 구성.</summary>
    public static string OpenCodeLimitReached(string window, string detail) => Lang switch
    {
        "ko" => $"{window} 한도 도달 · {detail}",
        "zh" => $"{window}限额已用尽 · {detail}",
        "ja" => $"{window}の上限に到達 · {detail}",
        _ => $"{window} limit reached · {detail}"
    };
    public static string OpenCodeLimitUsingCredits(string time) => Lang switch
    {
        "ko" => $"{time} 동안 크레딧으로 계속 사용",
        "zh" => $"接下来 {time} 使用额度继续",
        "ja" => $"今後 {time} はクレジットで継続",
        _ => $"using credits for the next {time}"
    };
    public static string OpenCodeLimitGoEnds(string time) => Lang switch
    {
        "ko" => $"{time} 후 Go 종료",
        "zh" => $"{time} 后 Go 结束",
        "ja" => $"{time} 後に Go 終了",
        _ => $"Go ends in {time}"
    };
    public static string OpenCodeLimitResumes(string time) => Lang switch
    {
        "ko" => $"{time} 후 재개",
        "zh" => $"{time} 后恢复",
        "ja" => $"{time} 後に再開",
        _ => $"Go resumes in {time}"
    };

    /// <summary>추가 사용 켜짐 — 한도를 넘기면 작업공간 크레딧으로 이어 쓴다.</summary>
    public static string OpenCodeExtraUsageOn => Lang switch
    {
        "ko" => "추가 사용 켜짐",
        "zh" => "额外用量已开启",
        "ja" => "追加利用オン",
        _ => "Extra usage on"
    };
    public static string OpenCodeCredits(string amount) => Lang switch
    {
        "ko" => $"크레딧 {amount}",
        "zh" => $"额度 {amount}",
        "ja" => $"クレジット {amount}",
        _ => $"Credits {amount}"
    };
    public static string OpenCodeResetAt(string value) => Lang switch
    {
        "ko" => $"초기화 {value}",
        "zh" => $"重置 {value}",
        "ja" => $"リセット {value}",
        _ => $"Resets {value}"
    };

    public static string OpenCodeQuotaNotPublished => Lang switch
    {
        "ko" => "할당량 총량 미공개 · 실제 누적 사용량만 표시",
        "zh" => "配额总量未公开 · 仅显示实际累计用量",
        "ja" => "割り当て総量は非公開 · 実際の累積使用量のみ表示",
        _ => "Quota total is not published · showing actual accumulated usage only"
    };
    public static string OpenCodeFreeLimitReached => Lang switch { "ko" => "무료 한도 소진", "zh" => "免费配额已用尽", "ja" => "無料枠を使い切りました", _ => "Free limit reached" };
    public static string OpenCodeGoLimitReached => Lang switch { "ko" => "OpenCode Go 한도 소진", "zh" => "OpenCode Go 配额已用尽", "ja" => "OpenCode Go 上限に到達", _ => "OpenCode Go limit reached" };
    public static string OpenCodeRetryAt(string value) => Lang switch
    {
        "ko" => $"{value} 초기화",
        "zh" => $"{value} 重置",
        "ja" => $"{value} にリセット",
        _ => $"resets {value}"
    };

    public static string OpenCodeDbNotFound => Lang switch
    {
        "ko" => "OpenCode 로컬 DB를 찾지 못했습니다.",
        "zh" => "未找到 OpenCode 本地数据库。",
        "ja" => "OpenCode のローカル DB が見つかりません。",
        _ => "OpenCode local database was not found."
    };

    /// <summary>OpenCode 로컬 DB 형식이 바뀌어 집계를 못 할 때(#115) — 조용히 "사용 없음" 으로 보이지 않게.</summary>
    public static string OpenCodeDbFormatChanged => Lang switch
    {
        "ko" => "OpenCode 기록 형식이 바뀌어 사용량을 읽지 못했습니다. 앱 업데이트를 확인하세요.",
        "zh" => "OpenCode 记录格式已更改，无法读取用量。请检查应用更新。",
        "ja" => "OpenCode の記録形式が変わったため使用量を読み取れませんでした。アプリの更新を確認してください。",
        _ => "OpenCode's record format changed, so usage could not be read. Check for an app update."
    };

    public static string OpenCodeNoUsageToday => Lang switch
    {
        "ko" => "오늘 OpenCode 사용 기록이 아직 없습니다.",
        "zh" => "今天还没有 OpenCode 使用记录。",
        "ja" => "本日の OpenCode 使用記録はまだありません。",
        _ => "No OpenCode usage has been recorded today yet."
    };

    public static string TrayDisplayMode => CurrentLang switch
    {
        "ko" => "트레이 표시 기준",
        "zh" => "托盘显示标准",
        "ja" => "トレイ表示基準",
        _ => "Tray Display Base"
    };

    public static string DailyTokenGoal => CurrentLang switch
    {
        "ko" => "일일 목표 토큰 (출력)",
        "zh" => "每日目标令牌 (输出)",
        "ja" => "1日の目標トークン (出力)",
        _ => "Daily Token Goal (Output)"
    };

    public static string ProjectPage => CurrentLang switch
    {
        "ko" => "프로젝트 페이지",
        "zh" => "项目页面",
        "ja" => "プロジェクトページ",
        _ => "Project Page"
    };

    public static string HideInactiveProviders => CurrentLang switch
    {
        "ko" => "데이터 없는 공급자 숨기기",
        "zh" => "隐藏无数据的供应商",
        "ja" => "データのないプロバイダーを隠す",
        _ => "Hide inactive providers"
    };

    public static string VisibleProviders => CurrentLang switch
    {
        "ko" => "표시할 에이전트 선택",
        "zh" => "选择要显示的代理",
        "ja" => "表示するエージェントを選択",
        _ => "Select agents to display"
    };


    public static string SubscriptionExpired => CurrentLang switch
    {
        "ko" => "구독 만료",
        "zh" => "订阅已过期",
        "ja" => "サブスクリプション期限切れ",
        _ => "Sub Expired"
    };

    private static string FormatTokenShort(long tokens) =>

        tokens >= 1_000_000 ? $"{tokens / 1_000_000.0:F1}M" :
        tokens >= 1_000 ? $"{tokens / 1_000.0:F1}K" :
        tokens.ToString();

    public static string ApiError(string msg) => Lang switch
    {
        "ko" => $"API 오류: {msg}",
        "zh" => $"API 错误: {msg}",
        "ja" => $"API エラー: {msg}",
        _ => $"API error: {msg}"
    };

    public static string ApiPermissionDenied => Lang switch
    {
        "ko" => "API 접근 권한이 없거나 요청을 처리할 수 없습니다. (잠시 후 자동 재시도)",
        "zh" => "无 API 访问权限或无法处理请求。（稍后将自动重试）",
        "ja" => "API アクセス権限がないか、リクエストを処理できません。（しばらくして自動再試行）",
        _ => "No API permission or unable to process request. (Auto-retry shortly)"
    };

    public static string UpdateHashMismatch => Lang switch
    {
        "ko" => "다운로드된 파일이 손상되었거나 변조되었습니다. 다시 시도하거나 개발자에게 보고하세요.",
        "zh" => "下载的文件已损坏或被篡改。请重试或向开发者报告。",
        "ja" => "ダウンロードしたファイルが破損しているか、改ざんされています。再試行するか開発者に報告してください。",
        _ => "Downloaded file is corrupted or may have been tampered with. Please retry or report to the developer."
    };

    public static string UpdateDownloadFailed(string msg) => Lang switch
    {
        "ko" => $"업데이트 다운로드 실패: {msg}",
        "zh" => $"更新下载失败: {msg}",
        "ja" => $"アップデートダウンロード失敗: {msg}",
        _ => $"Update download failed: {msg}"
    };

    public static string Unavailable => Lang switch
    {
        "ko" => "데이터 없음",
        "zh" => "无数据",
        "ja" => "データなし",
        _ => "No data"
    };

    // Language
    public static string LanguageSection => Lang switch
    {
        "ko" => "언어",
        "zh" => "语言",
        "ja" => "言語",
        _ => "Language"
    };

    public static string LanguageSystem => Lang switch
    {
        "ko" => "시스템 언어",
        "zh" => "系统语言",
        "ja" => "システム言語",
        _ => "System Language"
    };

    // Polling interval
    public static string PollingInterval => Lang switch
    {
        "ko" => "갱신 주기",
        "zh" => "刷新间隔",
        "ja" => "更新間隔",
        _ => "Refresh Interval"
    };

    public static string PollingIntervalHint => Lang switch
    {
        "ko" => "분 단위 (최소 1분, 기본값: 2분)",
        "zh" => "分钟 (最小1分钟, 默认2分钟)",
        "ja" => "分単位 (最小1分, デフォルト2分)",
        _ => "Minutes (min 1, default 2)"
    };

    public static string PollingIntervalInvalid => Lang switch
    {
        "ko" => "1 이상의 숫자를 입력하세요",
        "zh" => "请输入1以上的数字",
        "ja" => "1以上の数字を入力してください",
        _ => "Enter a number greater than 0"
    };

    public static string UsageSyncTitle => Lang switch
    {
        "ko" => "공유 폴더 동기화 (네트워크가 다른 PC용)",
        "zh" => "共享文件夹同步 (用于不同网络的电脑)",
        "ja" => "共有フォルダー同期 (別ネットワークのPC向け)",
        _ => "Shared-folder sync (for PCs on other networks)"
    };

    public static string UsageSyncEnabled => Lang switch
    {
        "ko" => "공유 폴더로 사용량 동기화",
        "zh" => "通过共享文件夹同步用量",
        "ja" => "共有フォルダーで使用量を同期",
        _ => "Sync usage through a shared folder"
    };

    public static string UsageSyncDescription => Lang switch
    {
        "ko" => "각 PC가 민감정보 없는 일일 스냅샷만 저장하고, 화면에는 장치별 사용량 합산과 최신 할당량을 표시합니다.",
        "zh" => "每台设备只保存不含敏感信息的每日快照，并在界面中合并显示各设备用量和最新配额。",
        "ja" => "各PCは機密情報を含まない日次スナップショットだけを保存し、画面では端末別使用量の合算と最新の上限を表示します。",
        _ => "Each PC stores only non-sensitive daily snapshots and shows merged device usage with the newest quota."
    };

    public static string UsageSyncFolder => Lang switch
    {
        "ko" => "공유 폴더",
        "zh" => "共享文件夹",
        "ja" => "共有フォルダー",
        _ => "Shared folder"
    };

    public static string UsageSyncBrowse => Lang switch
    {
        "ko" => "찾기",
        "zh" => "浏览",
        "ja" => "参照",
        _ => "Browse"
    };

    public static string UsageSyncDisabled => Lang switch
    {
        "ko" => "동기화 꺼짐",
        "zh" => "同步已关闭",
        "ja" => "同期はオフです",
        _ => "Sync off"
    };

    public static string UsageSyncFolderRequired => Lang switch
    {
        "ko" => "켜려면 공유 폴더를 선택하세요.",
        "zh" => "启用前请选择共享文件夹。",
        "ja" => "有効にするには共有フォルダーを選択してください。",
        _ => "Choose a shared folder to turn sync on."
    };

    public static string UsageSyncReady => Lang switch
    {
        "ko" => "동기화 준비됨",
        "zh" => "同步已就绪",
        "ja" => "同期準備完了",
        _ => "Sync ready"
    };

    public static string UsageSyncFolderWillBeCreated => Lang switch
    {
        "ko" => "다음 갱신 때 폴더를 만들고 스냅샷을 저장합니다.",
        "zh" => "下次刷新时会创建文件夹并保存快照。",
        "ja" => "次回更新時にフォルダーを作成してスナップショットを保存します。",
        _ => "The folder will be created and written on the next refresh."
    };

    public static string UsageSyncBrowseDialogTitle => Lang switch
    {
        "ko" => "사용량 동기화 폴더 선택",
        "zh" => "选择用量同步文件夹",
        "ja" => "使用量同期フォルダーを選択",
        _ => "Choose usage sync folder"
    };

    public static string UsageSyncFailed(string message) => Lang switch
    {
        "ko" => $"동기화 실패: {message}",
        "zh" => $"同步失败: {message}",
        "ja" => $"同期失敗: {message}",
        _ => $"Sync failed: {message}"
    };

    public static string UsageSyncMergedDevices(int count) => Lang switch
    {
        "ko" => $"{count}대 PC 합산",
        "zh" => $"已合并 {count} 台设备",
        "ja" => $"{count}台のPCを合算",
        _ => $"Merged from {count} PCs"
    };

    public static string UsageSyncQuotaFromDevice(string deviceName, string observedAt) => Lang switch
    {
        "ko" => $"{deviceName}의 {observedAt} 스냅샷으로 표시 중",
        "zh" => $"正在显示 {deviceName} 于 {observedAt} 的快照",
        "ja" => $"{deviceName} の {observedAt} スナップショットを表示中",
        _ => $"Showing {deviceName} snapshot from {observedAt}"
    };

    /// <summary>
    /// 다른 PC 가 오늘 관측한 공식 할당량은 있는데 유효시간만 지난 상태.
    /// 이 PC 는 로그인한 적도, 할 이유도 없으므로 로그인 버튼 대신 이 안내를 보여준다.
    /// </summary>
    public static string UsageSyncQuotaStale(string deviceName, string observedAt) => Lang switch
    {
        "ko" => $"{deviceName}의 {observedAt} 값 · 갱신 대기 중",
        "zh" => $"{deviceName} 于 {observedAt} 的数据 · 等待更新",
        "ja" => $"{deviceName} の {observedAt} の値 · 更新待ち",
        _ => $"{deviceName} value from {observedAt} · awaiting refresh"
    };

    // ===== 날씨 (v1.29.0) =====
    public static string WeatherTab => Lang switch
    {
        "ko" => "날씨",
        "zh" => "天气",
        "ja" => "天気",
        _ => "Weather"
    };

    public static string WeatherSettingsTitle => Lang switch
    {
        "ko" => "날씨 알림 설정",
        "zh" => "天气通知设置",
        "ja" => "天気通知設定",
        _ => "Weather Alert Settings"
    };

    public static string WeatherEnabled => Lang switch
    {
        "ko" => "날씨 알림 사용",
        "zh" => "启用天气通知",
        "ja" => "天気通知を有効にする",
        _ => "Enable weather alerts"
    };

    public static string WeatherShowInTrayTooltip => Lang switch
    {
        "ko" => "트레이 툴팁에 날씨 표시",
        "zh" => "在托盘提示中显示天气",
        "ja" => "トレイツールチップに天気を表示",
        _ => "Show weather in tray tooltip"
    };

    public static string WeatherLocation => Lang switch
    {
        "ko" => "위치",
        "zh" => "位置",
        "ja" => "位置",
        _ => "Location"
    };

    public static string WeatherSearchPlaceholder => Lang switch
    {
        "ko" => "도시명 또는 우편번호 검색...",
        "zh" => "搜索城市或邮政编码...",
        "ja" => "都市名または郵便番号で検索...",
        _ => "Search city or postal code..."
    };

    public static string WeatherSearch => Lang switch
    {
        "ko" => "검색",
        "zh" => "搜索",
        "ja" => "検索",
        _ => "Search"
    };

    public static string WeatherUseCurrentLocation => Lang switch
    {
        "ko" => "현재 위치 사용",
        "zh" => "使用当前位置",
        "ja" => "現在地を使用",
        _ => "Use current location"
    };

    public static string WeatherDailyForecast => Lang switch
    {
        "ko" => "매일 예보 알림",
        "zh" => "每日预报通知",
        "ja" => "毎日の予報通知",
        _ => "Daily forecast alert"
    };

    public static string WeatherDailyForecastTime => Lang switch
    {
        "ko" => "알림 시각 (HH:mm)",
        "zh" => "通知时间 (HH:mm)",
        "ja" => "通知時刻 (HH:mm)",
        _ => "Alert time (HH:mm)"
    };

    public static string WeatherConditionAlerts => Lang switch
    {
        "ko" => "기상 조건 알림",
        "zh" => "天气条件通知",
        "ja" => "気象条件通知",
        _ => "Condition alerts"
    };

    public static string WeatherRainProbabilityThreshold => Lang switch
    {
        "ko" => "강수확률 임계값 (%)",
        "zh" => "降水概率阈值 (%)",
        "ja" => "降水確率閾値 (%)",
        _ => "Rain probability threshold (%)"
    };

    public static string WeatherHighTemperatureThreshold => Lang switch
    {
        "ko" => "폭염 임계값 (°C)",
        "zh" => "高温阈值 (°C)",
        "ja" => "高温閾値 (°C)",
        _ => "Heat threshold (°C)"
    };

    public static string WeatherLowTemperatureThreshold => Lang switch
    {
        "ko" => "한파 임계값 (°C)",
        "zh" => "低温阈值 (°C)",
        "ja" => "低温閾値 (°C)",
        _ => "Cold threshold (°C)"
    };

    public static string WeatherWindSpeedThreshold => Lang switch
    {
        "ko" => "강풍 임계값 (km/h)",
        "zh" => "强风阈值 (km/h)",
        "ja" => "強風閾値 (km/h)",
        _ => "Wind threshold (km/h)"
    };

    public static string WeatherOfficialAlerts => Lang switch
    {
        "ko" => "공식 기상 특보 알림",
        "zh" => "官方气象警报通知",
        "ja" => "公式気象警報通知",
        _ => "Official weather alerts"
    };

    public static string WeatherOfficialAlertsHint => Lang switch
    {
        "ko" => "미국(NWS)과 일본(기상청) 위치에서만 공식 특보를 조회합니다. 일본은 경보 이상만 알립니다",
        "zh" => "仅美国（NWS）和日本（气象厅）位置可获取官方警报。日本仅通知警报级别以上",
        "ja" => "米国（NWS）と日本（気象庁）の位置でのみ公式警報を取得。日本は警報以上のみ通知",
        _ => "Official alerts available for US (NWS) and Japan (JMA) locations only. Japan: warnings and above"
    };

    // ===== 날씨 데이터 소스 (v1.37.0) =====

    public static string WeatherDataSource => Lang switch
    {
        "ko" => "데이터 소스",
        "zh" => "数据源",
        "ja" => "データソース",
        _ => "Data source"
    };

    public static string WeatherForecastSource => Lang switch
    {
        "ko" => "예보 제공처",
        "zh" => "预报提供方",
        "ja" => "予報提供元",
        _ => "Forecast source"
    };

    public static string WeatherForecastModel => Lang switch
    {
        "ko" => "예보 모델",
        "zh" => "预报模型",
        "ja" => "予報モデル",
        _ => "Forecast model"
    };

    public static string WeatherForecastSourceHint => Lang switch
    {
        "ko" => "선택한 소스가 응답하지 않으면 다른 소스로 자동 전환합니다. 모델은 Open-Meteo 에만 적용되며, MET Norway 는 강수확률을 제공하지 않아 비 알림이 동작하지 않습니다",
        "zh" => "所选数据源无响应时将自动切换到其他源。模型仅适用于 Open-Meteo；MET Norway 不提供降水概率，因此降雨提醒不会触发",
        "ja" => "選択したソースが応答しない場合は自動的に他のソースへ切り替えます。モデルは Open-Meteo のみ適用され、MET Norway は降水確率を提供しないため雨の通知は動作しません",
        _ => "Falls back to another source if the selected one returns no data. Model applies to Open-Meteo only; MET Norway provides no precipitation probability, so rain alerts stay silent"
    };

    /// <summary>예보 제공처 표시명. 기관명은 고유명사라 언어별로 번역하지 않는다.</summary>
    public static string WeatherForecastSourceName(string sourceId) => sourceId switch
    {
        "auto" => Lang switch
        {
            "ko" => "자동 (권장)",
            "zh" => "自动（推荐）",
            "ja" => "自動（推奨）",
            _ => "Automatic (recommended)"
        },
        "open-meteo" => "Open-Meteo",
        "met-norway" => "MET Norway",
        _ => sourceId
    };

    /// <summary>예보 모델 표시명. 모델 식별자는 기관 약칭이라 그대로 두고 설명만 붙인다.</summary>
    public static string WeatherForecastModelName(string modelId) => modelId switch
    {
        "best_match" => Lang switch
        {
            "ko" => "자동 선택 (권장)",
            "zh" => "自动选择（推荐）",
            "ja" => "自動選択（推奨）",
            _ => "Auto-select (recommended)"
        },
        "ecmwf_ifs025" => "ECMWF IFS",
        "gfs_seamless" => "NOAA GFS",
        "icon_seamless" => "DWD ICON",
        "ukmo_seamless" => "UK Met Office",
        "jma_seamless" => "JMA",
        "metno_seamless" => "MET Norway",
        _ => modelId
    };

    public static string WeatherSearchNoResults => Lang switch
    {
        "ko" => "검색 결과 없음",
        "zh" => "无搜索结果",
        "ja" => "検索結果なし",
        _ => "No results found"
    };

    public static string WeatherSearchFailed => Lang switch
    {
        "ko" => "위치 검색 실패",
        "zh" => "位置搜索失败",
        "ja" => "位置検索に失敗",
        _ => "Location search failed"
    };

    public static string WeatherCurrentUnavailable => Lang switch
    {
        "ko" => "날씨 정보 없음",
        "zh" => "天气信息不可用",
        "ja" => "天気情報なし",
        _ => "Weather unavailable"
    };

    public static string WeatherForecastTitle => Lang switch
    {
        "ko" => "오늘의 날씨",
        "zh" => "今日天气",
        "ja" => "今日の天気",
        _ => "Today's Weather"
    };

    public static string TestWeatherNotification => Lang switch
    {
        "ko" => "날씨 알림 테스트",
        "zh" => "天气通知测试",
        "ja" => "天気通知テスト",
        _ => "Test weather alert"
    };

    public static string TestWeatherHint => Lang switch
    {
        "ko" => "현재 날씨 정보로 알림을 전송합니다",
        "zh" => "当前天气信息发送通知",
        "ja" => "現在の天気情報で通知を送信します",
        _ => "Sends a notification with current weather info"
    };

    public static string TestWeatherNoLocation => Lang switch
    {
        "ko" => "위치가 설정되지 않았습니다",
        "zh" => "未设置位置",
        "ja" => "位置が設定されていません",
        _ => "No location set"
    };

    public static string TestWeatherNoData => Lang switch
    {
        "ko" => "날씨 데이터를 불러오지 못했습니다",
        "zh" => "无法加载天气数据",
        "ja" => "天気データを読み込めませんでした",
        _ => "Could not load weather data"
    };

    public static string WeatherWarningTitle => Lang switch
    {
        "ko" => "기상 알림",
        "zh" => "天气警报",
        "ja" => "気象アラート",
        _ => "Weather Alert"
    };

    public static string WeatherClear => Lang switch
    {
        "ko" => "맑음",
        "zh" => "晴",
        "ja" => "晴れ",
        _ => "Clear"
    };

    public static string WeatherMainlyClear => Lang switch
    {
        "ko" => "대체로 맑음",
        "zh" => "大部晴朗",
        "ja" => "おおむね晴れ",
        _ => "Mainly Clear"
    };

    public static string WeatherPartlyCloudy => Lang switch
    {
        "ko" => "구름 조금",
        "zh" => "多云",
        "ja" => "所々曇り",
        _ => "Partly Cloudy"
    };

    public static string WeatherOvercast => Lang switch
    {
        "ko" => "흐림",
        "zh" => "阴",
        "ja" => "曇り",
        _ => "Overcast"
    };

    public static string WeatherFog => Lang switch
    {
        "ko" => "안개",
        "zh" => "雾",
        "ja" => "霧",
        _ => "Fog"
    };

    public static string WeatherDrizzle => Lang switch
    {
        "ko" => "이슬비",
        "zh" => "毛毛雨",
        "ja" => "霧雨",
        _ => "Drizzle"
    };

    public static string WeatherRain => Lang switch
    {
        "ko" => "비",
        "zh" => "雨",
        "ja" => "雨",
        _ => "Rain"
    };

    public static string WeatherSnow => Lang switch
    {
        "ko" => "눈",
        "zh" => "雪",
        "ja" => "雪",
        _ => "Snow"
    };

    public static string WeatherThunderstorm => Lang switch
    {
        "ko" => "뇌우",
        "zh" => "雷暴",
        "ja" => "雷雨",
        _ => "Thunderstorm"
    };

    public static string WeatherUnknown => Lang switch
    {
        "ko" => "알 수 없음",
        "zh" => "未知",
        "ja" => "不明",
        _ => "Unknown"
    };

    public static string WeatherRainProbability(int percent) => Lang switch
    {
        "ko" => $"강수확률 {percent}%",
        "zh" => $"降水概率 {percent}%",
        "ja" => $"降水確率 {percent}%",
        _ => $"Rain {percent}%"
    };

    public static string WeatherRainWarning(int percent) => Lang switch
    {
        "ko" => $"강수확률 {percent}%",
        "zh" => $"降水概率 {percent}%",
        "ja" => $"降水確率 {percent}%",
        _ => $"Precipitation probability {percent}%"
    };

    public static string WeatherHeatWarning(double temp) => Lang switch
    {
        "ko" => $"최고 {temp:F0}°C 예보",
        "zh" => $"预报最高 {temp:F0}°C",
        "ja" => $"最高 {temp:F0}°C 予報",
        _ => $"High of {temp:F0}°C forecast"
    };

    public static string WeatherColdWarning(double temp) => Lang switch
    {
        "ko" => $"최저 {temp:F0}°C 예보",
        "zh" => $"预报最低 {temp:F0}°C",
        "ja" => $"最低 {temp:F0}°C 予報",
        _ => $"Low of {temp:F0}°C forecast"
    };

    public static string WeatherWindWarning(double speed) => Lang switch
    {
        "ko" => $"최대 풍속 {speed:F0} km/h 예보",
        "zh" => $"预报最大风速 {speed:F0} km/h",
        "ja" => $"最大風速 {speed:F0} km/h 予報",
        _ => $"Wind up to {speed:F0} km/h forecast"
    };

    public static string WeatherTooltipFormat(string location, double temp, string condition) => Lang switch
    {
        "ko" => $"{location} {temp:F0}°C {condition}",
        "zh" => $"{location} {temp:F0}°C {condition}",
        "ja" => $"{location} {temp:F0}°C {condition}",
        _ => $"{location} {temp:F0}°C {condition}"
    };

    public static string WeatherDailyTemp(double min, double max) => Lang switch
    {
        "ko" => $"최저 {min:F0}°C / 최고 {max:F0}°C",
        "zh" => $"最低 {min:F0}°C / 最高 {max:F0}°C",
        "ja" => $"最低 {min:F0}°C / 最高 {max:F0}°C",
        _ => $"Low {min:F0}°C / High {max:F0}°C"
    };

    public static string WeatherCurrentTemp(double temp) => Lang switch
    {
        "ko" => $"현재 {temp:F0}°C",
        "zh" => $"当前 {temp:F0}°C",
        "ja" => $"現在 {temp:F0}°C",
        _ => $"Now {temp:F0}°C"
    };

    public static string WeatherFeelsLike(double temp) => Lang switch
    {
        "ko" => $"체감 {temp:F0}°C",
        "zh" => $"体感 {temp:F0}°C",
        "ja" => $"体感 {temp:F0}°C",
        _ => $"feels like {temp:F0}°C"
    };

    // ── 휴대폰 앱 연동 (#220) ──────────────────────────────────────────────

    public static string PcAliasTitle => Lang switch
    {
        "ko" => "이 PC 이름",
        "zh" => "此电脑名称",
        "ja" => "このPCの名前",
        _ => "This PC's name"
    };

    public static string PcAliasHint(string machineName) => Lang switch
    {
        "ko" => $"휴대폰·다른 PC·ntfy 알림에 이 이름으로 보입니다. 비우면 컴퓨터 이름({machineName})을 씁니다.",
        "zh" => $"手机、其他电脑和 ntfy 通知中显示此名称。留空则使用计算机名（{machineName}）。",
        "ja" => $"スマホ・他のPC・ntfy通知にこの名前で表示されます。空欄ならコンピューター名（{machineName}）を使います。",
        _ => $"Phones, other PCs and ntfy alerts show this name. Leave empty to use the computer name ({machineName})."
    };

    // ── Claude 계정 별명 (#307) ──────────────────────────────────────────────

    public static string ClaudeAccountAliasTitle => Lang switch
    {
        "ko" => "Claude 계정 별명",
        "zh" => "Claude 账户别名",
        "ja" => "Claude アカウントの別名",
        _ => "Claude account nickname"
    };

    /// <summary>accountLabel: 지금 로그인한 계정 이름("김민준 · Acme Corp"). 읽지 못했으면 빈 문자열.</summary>
    public static string ClaudeAccountAliasHint(string accountLabel)
    {
        var account = string.IsNullOrWhiteSpace(accountLabel) ? "" : accountLabel.Trim();
        return Lang switch
        {
            "ko" => (account.Length > 0 ? $"지금 로그인한 계정({account})에만 붙습니다. " : "지금 로그인한 계정에만 붙습니다. ")
                    + "휴대폰 앱 알림 제목 앞에 [별명]으로 보이고, 팝업·휴대폰 계정 카드에는 계정 이름 대신 보입니다. PC 동기화로 연결된 다른 PC 도 같은 별명을 씁니다. 비우면 계정 이름을 씁니다.",
            "zh" => (account.Length > 0 ? $"仅用于当前登录的账户（{account}）。" : "仅用于当前登录的账户。")
                    + "手机应用通知标题前会显示 [别名]，弹出窗口和手机账户卡片会用它代替账户名称。通过电脑同步连接的其他电脑也会使用同一别名。留空则使用账户名称。",
            "ja" => (account.Length > 0 ? $"いまログインしているアカウント（{account}）にだけ付きます。" : "いまログインしているアカウントにだけ付きます。")
                    + "スマホアプリの通知タイトルの先頭に [別名] と表示され、ポップアップとスマホのアカウントカードではアカウント名の代わりに表示されます。PC同期でつながった他のPCも同じ別名を使います。空欄ならアカウント名を使います。",
            _ => (account.Length > 0 ? $"Applies only to the account you're signed in to ({account}). " : "Applies only to the account you're signed in to. ")
                 + "Phone app alerts start with [nickname], and the popup and phone account cards show it instead of the account name. PCs linked by PC sync use the same nickname. Leave empty to use the account name."
        };
    }

    public static string ClaudeAccountAliasSignedOut => Lang switch
    {
        "ko" => "Claude 에 로그인하면 계정마다 별명을 붙일 수 있습니다.",
        "zh" => "登录 Claude 后即可为每个账户设置别名。",
        "ja" => "Claude にログインすると、アカウントごとに別名を付けられます。",
        _ => "Sign in to Claude to give each account a nickname."
    };

    public static string MobileTitle => Lang switch
    {
        "ko" => "휴대폰·PC 연결",
        "zh" => "手机·电脑连接",
        "ja" => "スマホ・PC接続",
        _ => "Phone & PC link"
    };

    public static string MobileEnabled => Lang switch
    {
        "ko" => "이 PC에 연결 허용 (휴대폰 앱·다른 PC)",
        "zh" => "允许连接到此电脑 (手机应用·其他电脑)",
        "ja" => "このPCへの接続を許可 (スマホアプリ・他のPC)",
        _ => "Allow connections to this PC (phone app, other PCs)"
    };

    public static string MobileDescription => Lang switch
    {
        "ko" => "휴대폰 앱이 QR 한 번으로 이 PC에 직접 연결해 실시간 사용량을 받습니다. 중계 서버는 없고, 같은 계정을 쓰는 PC들은 앱에서 한 계정으로 묶여 보입니다.",
        "zh" => "手机应用扫描一次二维码即可直接连接此电脑并实时接收用量。没有中转服务器，使用同一账号的电脑在应用中会合并为一个账号显示。",
        "ja" => "スマホアプリがQRコード1回でこのPCに直接つながり、使用量をリアルタイムで受け取ります。中継サーバーはなく、同じアカウントのPCはアプリで1つのアカウントにまとまって表示されます。",
        _ => "The phone app connects straight to this PC with one QR scan and gets live usage. There is no relay server, and PCs that share an account appear as one account in the app."
    };

    public static string MobilePathLan => Lang switch
    {
        "ko" => "같은 Wi-Fi·LAN (암호화)",
        "zh" => "同一 Wi-Fi/局域网 (加密)",
        "ja" => "同じWi-Fi・LAN (暗号化)",
        _ => "Same Wi-Fi / LAN (encrypted)"
    };

    public static string MobilePathTailscale => Lang switch
    {
        "ko" => "Tailscale (밖에서도 연결)",
        "zh" => "Tailscale (外网也可连接)",
        "ja" => "Tailscale (外出先からも接続)",
        _ => "Tailscale (works away from home)"
    };

    public static string MobileConnectButton => Lang switch
    {
        "ko" => "휴대폰 연결… (QR 표시)",
        "zh" => "连接手机… (显示二维码)",
        "ja" => "スマホを接続… (QR表示)",
        _ => "Connect phone… (show QR)"
    };

    public static string MobileStatusOff => Lang switch
    {
        "ko" => "꺼짐 — 휴대폰용 포트를 열지 않습니다",
        "zh" => "已关闭 — 不开放手机端口",
        "ja" => "オフ — スマホ用ポートを開きません",
        _ => "Off — no port is opened for phones"
    };

    public static string MobileStatusPaired(int count) => Lang switch
    {
        "ko" => count == 0 ? "켜짐 · 연결된 휴대폰 없음" : $"켜짐 · 연결된 휴대폰 {count}대",
        "zh" => count == 0 ? "已开启 · 没有已连接的手机" : $"已开启 · 已连接 {count} 部手机",
        "ja" => count == 0 ? "オン · 接続済みのスマホなし" : $"オン · 接続済みのスマホ {count}台",
        _ => count == 0 ? "On · no phone paired" : $"On · {count} phone(s) paired"
    };

    public static string MobileConnectTitle => Lang switch
    {
        "ko" => "휴대폰 연결",
        "zh" => "连接手机",
        "ja" => "スマホを接続",
        _ => "Connect Phone"
    };

    public static string MobileScanHint => Lang switch
    {
        "ko" => "휴대폰 앱에서 'PC 추가'를 누르고 이 QR을 스캔하세요. 앱이 없으면 휴대폰 기본 카메라로 찍으면 설치 안내 페이지가 열립니다.",
        "zh" => "在手机应用中点击\"添加电脑\"并扫描此二维码。如果还没有安装应用，用手机自带相机扫描会打开安装说明页面。",
        "ja" => "スマホアプリで「PCを追加」を押してこのQRをスキャンしてください。アプリがなければスマホの標準カメラで撮ると、インストール案内ページが開きます。",
        _ => "In the phone app, tap \"Add PC\" and scan this QR. Without the app, scan it with the phone's camera to open the install guide."
    };

    public static string MobileQrExpiresIn(int seconds) => Lang switch
    {
        "ko" => $"{seconds / 60}:{seconds % 60:00} 후 만료 · 한 번만 쓸 수 있습니다",
        "zh" => $"{seconds / 60}:{seconds % 60:00} 后过期 · 只能使用一次",
        "ja" => $"{seconds / 60}:{seconds % 60:00} 後に期限切れ · 1回のみ使用可",
        _ => $"Expires in {seconds / 60}:{seconds % 60:00} · single use"
    };

    public static string MobileQrExpired => Lang switch
    {
        "ko" => "QR이 만료되었습니다. '새 QR'을 누르세요.",
        "zh" => "二维码已过期，请点击\"新二维码\"。",
        "ja" => "QRの期限が切れました。「新しいQR」を押してください。",
        _ => "The QR expired. Click \"New QR\"."
    };

    public static string MobileNewQr => Lang switch
    {
        "ko" => "새 QR",
        "zh" => "新二维码",
        "ja" => "新しいQR",
        _ => "New QR"
    };

    public static string MobileStarting => Lang switch
    {
        "ko" => "연결 경로를 여는 중입니다…",
        "zh" => "正在打开连接路径…",
        "ja" => "接続経路を開いています…",
        _ => "Opening connection paths…"
    };

    public static string MobileNoPath => Lang switch
    {
        "ko" => "휴대폰이 닿을 주소가 없습니다. Wi-Fi·LAN에 연결되어 있는지, 또는 Tailscale이 켜져 있는지 확인하세요. 밖에서 연결하려면 이 PC와 휴대폰 모두 Tailscale이 필요합니다.",
        "zh" => "没有手机可访问的地址。请确认已连接 Wi-Fi/局域网，或 Tailscale 已开启。要在外网连接，这台电脑和手机都需要 Tailscale。",
        "ja" => "スマホが届くアドレスがありません。Wi-Fi・LANに接続しているか、またはTailscaleがオンか確認してください。外出先から接続するには、このPCとスマホの両方にTailscaleが必要です。",
        _ => "No address a phone can reach. Check that this PC is on Wi-Fi/LAN or that Tailscale is on. To connect from outside, both this PC and the phone need Tailscale."
    };

    public static string MobileServerError(string message) => Lang switch
    {
        "ko" => $"서버 오류: {message}",
        "zh" => $"服务器错误: {message}",
        "ja" => $"サーバーエラー: {message}",
        _ => $"Server error: {message}"
    };

    public static string MobilePathsHeader => Lang switch
    {
        "ko" => "연결 경로",
        "zh" => "连接路径",
        "ja" => "接続経路",
        _ => "Connection paths"
    };

    public static string MobileFirewallOk => Lang switch
    {
        "ko" => "방화벽 규칙: 설치됨 (LAN은 '개인' 네트워크에서만 열림)",
        "zh" => "防火墙规则: 已安装 (局域网仅在\"专用\"网络开放)",
        "ja" => "ファイアウォール規則: 設定済み (LANは「プライベート」ネットワークのみ)",
        _ => "Firewall rules: installed (LAN opens on Private networks only)"
    };

    public static string MobileFirewallMissing => Lang switch
    {
        "ko" => "방화벽 규칙이 없습니다. 추가하지 않으면 Windows가 연결을 막거나 허용 여부를 묻습니다.",
        "zh" => "没有防火墙规则。如果不添加，Windows 会阻止连接或询问是否允许。",
        "ja" => "ファイアウォール規則がありません。追加しないとWindowsが接続をブロックするか許可を尋ねます。",
        _ => "No firewall rules. Without them Windows blocks the connection or asks whether to allow it."
    };

    public static string MobileFirewallAdd => Lang switch
    {
        "ko" => "방화벽 규칙 추가 (관리자)",
        "zh" => "添加防火墙规则 (管理员)",
        "ja" => "ファイアウォール規則を追加 (管理者)",
        _ => "Add firewall rules (admin)"
    };

    public static string MobileFirewallCancelled => Lang switch
    {
        "ko" => "관리자 승인이 취소되어 규칙을 추가하지 않았습니다.",
        "zh" => "管理员授权已取消，未添加规则。",
        "ja" => "管理者の承認がキャンセルされたため、規則を追加しませんでした。",
        _ => "Admin approval was cancelled; no rules were added."
    };

    public static string MobileFirewallFailed => Lang switch
    {
        "ko" => "방화벽 규칙을 추가하지 못했습니다.",
        "zh" => "未能添加防火墙规则。",
        "ja" => "ファイアウォール規則を追加できませんでした。",
        _ => "Could not add the firewall rules."
    };

    public static string MobileDevicesHeader => Lang switch
    {
        "ko" => "연결된 휴대폰",
        "zh" => "已连接的手机",
        "ja" => "接続済みのスマホ",
        _ => "Paired phones"
    };

    public static string MobileNoDevices => Lang switch
    {
        "ko" => "아직 연결된 휴대폰이 없습니다.",
        "zh" => "还没有已连接的手机。",
        "ja" => "まだ接続済みのスマホはありません。",
        _ => "No phone is paired yet."
    };

    public static string MobileRevoke => Lang switch
    {
        "ko" => "연결 해제",
        "zh" => "解除连接",
        "ja" => "接続解除",
        _ => "Revoke"
    };

    public static string MobileRevokeConfirm(string name) => Lang switch
    {
        "ko" => $"'{name}'의 연결을 해제할까요? 다시 쓰려면 QR로 다시 연결해야 합니다.",
        "zh" => $"要解除\"{name}\"的连接吗？之后需要重新扫描二维码。",
        "ja" => $"「{name}」の接続を解除しますか？再び使うにはQRで再接続が必要です。",
        _ => $"Revoke '{name}'? It will need to scan a new QR to connect again."
    };

    public static string MobileDeviceSeen(string when) => Lang switch
    {
        "ko" => $"마지막 접속 {when}",
        "zh" => $"最后连接 {when}",
        "ja" => $"最終接続 {when}",
        _ => $"last seen {when}"
    };

    public static string MobileDeviceNeverSeen => Lang switch
    {
        "ko" => "아직 접속 기록 없음",
        "zh" => "尚无连接记录",
        "ja" => "まだ接続記録なし",
        _ => "not seen yet"
    };

    // ── 100milionseek(DeepSeek 무료 API) 일일 한도 (#306) ──

    /// <summary>팝업의 DeepSeek 섹션 이름(#311) — OpenCode 와 별도 줄.</summary>
    public static string HmsSectionTitle => Lang switch
    {
        "ko" => "DeepSeek",
        "zh" => "DeepSeek",
        "ja" => "DeepSeek",
        _ => "DeepSeek"
    };

    /// <summary>섹션 안 게이지 이름. 초기화 문구와 한 줄을 나눠 쓰므로 짧게 둔다.</summary>
    public static string HmsDailyLabel => Lang switch
    {
        "ko" => "오늘 토큰 한도",
        "zh" => "今日令牌额度",
        "ja" => "今日のトークン上限",
        _ => "Today's token allowance"
    };

    /// <summary>섹션 하단 출처 안내.</summary>
    public static string HmsSourceNote => Lang switch
    {
        "ko" => "100milionseek.top 에서 API 키로 읽음 · 매일 UTC 자정 초기화",
        "zh" => "通过 API 密钥从 100milionseek.top 读取 · 每天 UTC 零点重置",
        "ja" => "100milionseek.top から API キーで取得 · 毎日 UTC 0 時にリセット",
        _ => "Read from 100milionseek.top with your API key · resets daily at UTC midnight"
    };

    /// <summary>게이지 아래 한 줄 — "32.3M / 400.0M 사용 · 281회".</summary>
    public static string HmsSummary(string used, string limit, long requests) => Lang switch
    {
        "ko" => $"{used} / {limit} 사용 · {requests:N0}회",
        "zh" => $"已用 {used} / {limit} · {requests:N0} 次",
        "ja" => $"{used} / {limit} 使用 · {requests:N0} 回",
        _ => $"{used} / {limit} used · {requests:N0} req"
    };

    /// <summary>보너스 한도가 끝나는 시각 — 끝나면 하루 한도가 줄어든다.</summary>
    public static string HmsBonusEnds(string when) => Lang switch
    {
        "ko" => $"보너스 한도 {when}까지",
        "zh" => $"奖励额度至 {when}",
        "ja" => $"ボーナス枠は {when} まで",
        _ => $"bonus allowance until {when}"
    };

    public static string HmsInvalidKey => Lang switch
    {
        "ko" => "100milionseek 가 API 키를 거절했습니다 · 설정에서 키를 다시 넣어 주세요",
        "zh" => "100milionseek 拒绝了 API 密钥 · 请在设置中重新输入",
        "ja" => "100milionseek が API キーを拒否しました · 設定でキーを入れ直してください",
        _ => "100milionseek rejected the API key · enter it again in Settings"
    };

    public static string HmsUnavailable => Lang switch
    {
        "ko" => "100milionseek 사용량을 잠시 못 읽었습니다 · 곧 다시 시도",
        "zh" => "暂时无法读取 100milionseek 使用量 · 稍后重试",
        "ja" => "100milionseek の使用量を一時的に読めません · まもなく再試行",
        _ => "Couldn't read 100milionseek usage · retrying soon"
    };

    public static string HmsKeyTitle => Lang switch
    {
        "ko" => "DeepSeek (100milionseek) API 키",
        "zh" => "DeepSeek (100milionseek) API 密钥",
        "ja" => "DeepSeek (100milionseek) API キー",
        _ => "DeepSeek (100milionseek) API key"
    };

    public static string HmsKeyHint => Lang switch
    {
        "ko" => "키를 붙여넣고 [저장]을 누르면 팝업에 'DeepSeek' 줄이 생겨 오늘 토큰 한도를 보여 줍니다. 키는 암호화해 이 PC 에만 저장하고 100milionseek.top 에만 보냅니다.",
        "zh" => "粘贴密钥并点击 [保存] 后，弹窗中会出现“DeepSeek”一行，显示今日令牌额度。密钥加密后仅保存在本机，只发送到 100milionseek.top。",
        "ja" => "キーを貼り付けて [保存] を押すと、ポップアップに「DeepSeek」の行が現れ今日のトークン上限を表示します。キーは暗号化してこの PC にのみ保存し、100milionseek.top にだけ送ります。",
        _ => "Paste the key and press [Save] — a 'DeepSeek' row appears in the popup with today's token allowance. The key is encrypted, stored only on this PC, and sent only to 100milionseek.top."
    };

    public static string HmsKeySave => Lang switch
    {
        "ko" => "저장",
        "zh" => "保存",
        "ja" => "保存",
        _ => "Save"
    };

    /// <summary>저장 직후 한 번 — 다음 조회가 끝나면 팝업에 나타난다는 것을 알려 준다.</summary>
    public static string HmsKeyJustSaved => Lang switch
    {
        "ko" => "저장했습니다. 잠시 뒤 팝업의 'DeepSeek' 줄에 나타납니다.",
        "zh" => "已保存。稍后会出现在弹窗的“DeepSeek”一行中。",
        "ja" => "保存しました。まもなくポップアップの「DeepSeek」の行に表示されます。",
        _ => "Saved. It will appear in the popup's 'DeepSeek' row shortly."
    };

    public static string HmsKeySaved => Lang switch
    {
        "ko" => "저장된 키가 있습니다(암호화됨). 새로 넣으면 바뀝니다.",
        "zh" => "已保存密钥(已加密)。输入新密钥即可替换。",
        "ja" => "保存済みのキーがあります(暗号化済み)。新しく入力すると置き換わります。",
        _ => "A key is saved (encrypted). Enter a new one to replace it."
    };

    public static string HmsKeyClear => Lang switch
    {
        "ko" => "키 지우기",
        "zh" => "清除密钥",
        "ja" => "キーを消去",
        _ => "Clear key"
    };

    public static string MobileWatching(int count) => Lang switch
    {
        "ko" => count == 0 ? "" : $"지금 휴대폰 {count}대가 보는 중",
        "zh" => count == 0 ? "" : $"现在有 {count} 部手机正在查看",
        "ja" => count == 0 ? "" : $"いまスマホ {count}台が表示中",
        _ => count == 0 ? "" : $"{count} phone(s) watching now"
    };

    public static string MobileGetApp => Lang switch
    {
        "ko" => "휴대폰 앱 받기 (Android)",
        "zh" => "获取手机应用 (Android)",
        "ja" => "スマホアプリを入手 (Android)",
        _ => "Get the phone app (Android)"
    };

    /// <summary>트레이 메뉴의 상태 줄 — 첫 값을 받기 전(#403).</summary>
    public static string LoadingShort => Lang switch
    {
        "ko" => "불러오는 중…",
        "zh" => "加载中…",
        "ja" => "読み込み中…",
        _ => "Loading…"
    };

    /// <summary>트레이 메뉴의 다음 새로고침까지 남은 시간.</summary>
    public static string TrayNextRefresh(string remaining) => Lang switch
    {
        "ko" => $"다음 새로고침까지 {remaining}",
        "zh" => $"距下次刷新 {remaining}",
        "ja" => $"次の更新まで {remaining}",
        _ => $"Next refresh in {remaining}"
    };

    /// <summary>트레이 메뉴의 Claude 줄.</summary>
    public static string TrayClaudeUsage(string shortPercent, string longPercent) => Lang switch
    {
        "ko" => $"5시간 {shortPercent} · 7일 {longPercent}",
        "zh" => $"5小时 {shortPercent} · 7天 {longPercent}",
        "ja" => $"5時間 {shortPercent} · 7日 {longPercent}",
        _ => $"5h {shortPercent} · 7d {longPercent}"
    };

    /// <summary>트레이 메뉴의 OpenCode 줄(토큰 기준).</summary>
    public static string TrayOpenCodeUsage(string requests, string input, string output) => Lang switch
    {
        "ko" => $"{requests} · 입력 {input} · 출력 {output}",
        "zh" => $"{requests} · 输入 {input} · 输出 {output}",
        "ja" => $"{requests} · 入力 {input} · 出力 {output}",
        _ => $"{requests} · in {input} · out {output}"
    };

    public static string TestNotificationSentApp => Lang switch
    {
        "ko" => "✓ 전송됨 (Windows + 휴대폰 앱)",
        "zh" => "✓ 已发送（Windows + 手机应用）",
        "ja" => "✓ 送信済み（Windows + スマホアプリ）",
        _ => "✓ Sent (Windows + phone app)"
    };

    public static string TabConnect => Lang switch
    {
        "ko" => "연결",
        "zh" => "连接",
        "ja" => "接続",
        _ => "Connect"
    };

    /// <summary>설정 알림 페이지의 첫 묶음 제목(#403).</summary>
    public static string UsageAlertsSection => Lang switch
    {
        "ko" => "사용량 알림",
        "zh" => "用量提醒",
        "ja" => "使用量の通知",
        _ => "Usage alerts"
    };

    /// <summary>키나 앱 전용 로그인이 필요한 공급자 묶음 제목(#403).</summary>
    public static string ServiceConnectionsSection => Lang switch
    {
        "ko" => "서비스 연결",
        "zh" => "服务连接",
        "ja" => "サービス接続",
        _ => "Service connections"
    };

    /// <summary>창 닫기 버튼 설명.</summary>
    public static string Close => Lang switch
    {
        "ko" => "닫기",
        "zh" => "关闭",
        "ja" => "閉じる",
        _ => "Close"
    };

    public static string PhoneAlertsTitle => Lang switch
    {
        "ko" => "휴대폰 알림",
        "zh" => "手机通知",
        "ja" => "スマホ通知",
        _ => "Phone alerts"
    };

    public static string PhoneAlertsViaApp(int count) => Lang switch
    {
        "ko" => $"휴대폰 앱 {count}대로 암호화해 보냅니다(토픽 설정 불필요). 아래 ntfy 토픽은 앱 알림이 실패할 때만 씁니다.",
        "zh" => $"通过手机应用加密发送到 {count} 部手机(无需设置主题)。下方 ntfy 主题仅在应用通知失败时使用。",
        "ja" => $"スマホアプリ {count}台へ暗号化して送ります(トピック設定不要)。下の ntfy トピックはアプリ通知が失敗したときだけ使います。",
        _ => $"Sent encrypted to {count} phone app(s) — no topic needed. The ntfy topic below is used only if app delivery fails."
    };

    public static string PhoneAlertsNoApp => Lang switch
    {
        "ko" => "'연결' 탭에서 휴대폰 앱을 QR로 연결하면 토픽 없이 알림이 자동으로 연결됩니다. 앱이 없으면(iOS 등) 아래 ntfy 토픽으로 받습니다.",
        "zh" => "在\"连接\"标签用二维码连接手机应用后，无需主题即可自动接收通知。没有应用时(如 iOS)通过下方 ntfy 主题接收。",
        "ja" => "「接続」タブでスマホアプリをQRで接続すると、トピックなしで通知が自動で届きます。アプリがない場合(iOSなど)は下の ntfy トピックで受け取ります。",
        _ => "Connect the phone app by QR on the Connect tab and alerts are set up automatically, no topic needed. Without the app (e.g. iOS), use the ntfy topic below."
    };

    public static string PeerSyncTitle => Lang switch
    {
        "ko" => "PC 동기화",
        "zh" => "电脑同步",
        "ja" => "PC同期",
        _ => "PC sync"
    };

    public static string PeerSyncDescription => Lang switch
    {
        "ko" => "다른 PC의 동기화 코드를 붙여 넣으면 두 PC가 사용량을 직접 주고받습니다. 한 PC에만 연결해도 그룹 전체가 공유되고, Claude Code가 없는 PC도 그룹의 사용량을 보여 줍니다. 같은 Wi-Fi·LAN 또는 Tailscale로 닿아야 합니다.",
        "zh" => "粘贴另一台电脑的同步代码后，两台电脑直接交换用量。只需连接其中一台即可在整个组内共享，没有 Claude Code 的电脑也能显示组内用量。需要通过同一 Wi-Fi/局域网或 Tailscale 互通。",
        "ja" => "別のPCの同期コードを貼り付けると、2台のPCが使用量を直接やり取りします。1台に接続するだけでグループ全体で共有され、Claude CodeのないPCでもグループの使用量を表示します。同じWi-Fi・LANまたはTailscaleで届く必要があります。",
        _ => "Paste another PC's sync code and the two PCs exchange usage directly. Linking to one PC shares with the whole group, and a PC without Claude Code still shows the group's usage. The PCs must reach each other over the same Wi-Fi/LAN or Tailscale."
    };

    public static string PeerSyncCopyCode => Lang switch
    {
        "ko" => "이 PC의 동기화 코드 복사",
        "zh" => "复制此电脑的同步代码",
        "ja" => "このPCの同期コードをコピー",
        _ => "Copy this PC's sync code"
    };

    public static string PeerSyncCopied => Lang switch
    {
        "ko" => "복사했습니다. 5분 안에 다른 PC의 설정 → 연결에 붙여 넣으세요(한 번만 쓸 수 있습니다).",
        "zh" => "已复制。请在 5 分钟内粘贴到另一台电脑的 设置 → 连接 (仅可使用一次)。",
        "ja" => "コピーしました。5分以内に別のPCの 設定 → 接続 に貼り付けてください(1回のみ使用可)。",
        _ => "Copied. Paste it into the other PC's Settings → Connect within 5 minutes (single use)."
    };

    public static string PeerSyncCopyFailed => Lang switch
    {
        "ko" => "클립보드에 복사하지 못했습니다. 다시 눌러 주세요.",
        "zh" => "无法复制到剪贴板，请重试。",
        "ja" => "クリップボードにコピーできませんでした。もう一度押してください。",
        _ => "Couldn't copy to the clipboard. Please try again."
    };

    public static string PeerSyncCodeUnavailable => Lang switch
    {
        "ko" => "먼저 위의 '이 PC에 연결 허용'을 켜세요. 다른 PC가 이 PC에 닿을 주소가 있어야 코드를 만들 수 있습니다.",
        "zh" => "请先开启上方的\"允许连接到此电脑\"。需要有其他电脑可访问的地址才能生成代码。",
        "ja" => "先に上の「このPCへの接続を許可」をオンにしてください。他のPCが届くアドレスがないとコードを作れません。",
        _ => "Turn on \"Allow connections to this PC\" above first. A code needs an address the other PC can reach."
    };

    public static string PeerSyncPasteLabel => Lang switch
    {
        "ko" => "다른 PC의 동기화 코드",
        "zh" => "另一台电脑的同步代码",
        "ja" => "別のPCの同期コード",
        _ => "Another PC's sync code"
    };

    public static string PeerSyncJoin => Lang switch
    {
        "ko" => "연결",
        "zh" => "连接",
        "ja" => "接続",
        _ => "Link"
    };

    public static string PeerSyncJoining => Lang switch
    {
        "ko" => "연결하는 중…",
        "zh" => "正在连接…",
        "ja" => "接続中…",
        _ => "Linking…"
    };

    public static string PeerSyncJoined(string name) => Lang switch
    {
        "ko" => $"{name}와(과) 연결했습니다.",
        "zh" => $"已与 {name} 连接。",
        "ja" => $"{name} と接続しました。",
        _ => $"Linked with {name}."
    };

    public static string PeerSyncErrNotACode => Lang switch
    {
        "ko" => "동기화 코드가 아닙니다. 다른 PC에서 '이 PC의 동기화 코드 복사'로 받은 내용을 그대로 붙여 넣으세요.",
        "zh" => "这不是同步代码。请粘贴在另一台电脑上\"复制此电脑的同步代码\"得到的内容。",
        "ja" => "同期コードではありません。別のPCの「このPCの同期コードをコピー」で得た内容をそのまま貼り付けてください。",
        _ => "That isn't a sync code. Paste exactly what \"Copy this PC's sync code\" gave you on the other PC."
    };

    public static string PeerSyncErrSelf => Lang switch
    {
        "ko" => "이 PC 자신의 코드입니다. 다른 PC의 코드를 붙여 넣으세요.",
        "zh" => "这是本机的代码。请粘贴另一台电脑的代码。",
        "ja" => "このPC自身のコードです。別のPCのコードを貼り付けてください。",
        _ => "That's this PC's own code. Paste the other PC's code."
    };

    public static string PeerSyncErrExpired => Lang switch
    {
        "ko" => "코드가 만료되었습니다. 다른 PC에서 다시 복사하세요.",
        "zh" => "代码已过期。请在另一台电脑上重新复制。",
        "ja" => "コードの期限が切れました。別のPCでもう一度コピーしてください。",
        _ => "The code expired. Copy a new one on the other PC."
    };

    public static string PeerSyncErrLocked => Lang switch
    {
        "ko" => "잘못된 코드가 너무 많습니다. 몇 분 뒤 다시 시도하세요.",
        "zh" => "错误代码过多。请几分钟后再试。",
        "ja" => "誤ったコードが多すぎます。数分後に再試行してください。",
        _ => "Too many wrong codes. Try again in a few minutes."
    };

    public static string PeerSyncErrInvalid => Lang switch
    {
        "ko" => "코드가 맞지 않거나 이미 사용되었습니다. 다른 PC에서 다시 복사하세요.",
        "zh" => "代码不正确或已被使用。请在另一台电脑上重新复制。",
        "ja" => "コードが正しくないか、すでに使われています。別のPCでもう一度コピーしてください。",
        _ => "The code is wrong or already used. Copy a new one on the other PC."
    };

    public static string PeerSyncErrUnreachable(string reason) => Lang switch
    {
        "ko" => $"그 PC에 닿지 않습니다. 같은 Wi-Fi·LAN(Windows '개인' 네트워크)인지, 또는 Tailscale이 켜져 있는지, 그 PC의 방화벽 규칙을 확인하세요. ({reason})",
        "zh" => $"无法连接到该电脑。请确认在同一 Wi-Fi/局域网(Windows\"专用\"网络)或已开启 Tailscale，并检查该电脑的防火墙规则。({reason})",
        "ja" => $"そのPCに届きません。同じWi-Fi・LAN(Windowsの「プライベート」ネットワーク)か、Tailscaleがオンか、そのPCのファイアウォール規則を確認してください。({reason})",
        _ => $"Can't reach that PC. Check the same Wi-Fi/LAN (a Private network in Windows) or Tailscale, and that PC's firewall rules. ({reason})"
    };

    public static string PeerSyncConnected(string via) => Lang switch
    {
        "ko" => $"연결됨 · {via}",
        "zh" => $"已连接 · {via}",
        "ja" => $"接続中 · {via}",
        _ => $"Connected · {via}"
    };

    public static string PeerSyncNotConnected => Lang switch
    {
        "ko" => "연결 안 됨 — 그 PC가 켜지면 자동으로 다시 연결합니다",
        "zh" => "未连接 — 该电脑开机后会自动重连",
        "ja" => "未接続 — そのPCが起動すると自動で再接続します",
        _ => "Not connected — reconnects automatically when that PC is on"
    };

    public static string PeerSyncRevoked => Lang switch
    {
        "ko" => "그 PC에서 연결이 해제되었습니다. 지우고 새 코드로 다시 연결하세요.",
        "zh" => "该电脑已解除连接。请删除后用新代码重新连接。",
        "ja" => "そのPCで接続が解除されました。削除して新しいコードで再接続してください。",
        _ => "That PC removed this link. Remove it and link again with a new code."
    };

    public static string PeerSyncIncoming => Lang switch
    {
        "ko" => "이 PC에 연결해 둔 PC",
        "zh" => "已连接到此电脑的电脑",
        "ja" => "このPCに接続しているPC",
        _ => "Linked to this PC"
    };

    public static string PeerSyncRemove => Lang switch
    {
        "ko" => "해제",
        "zh" => "解除",
        "ja" => "解除",
        _ => "Remove"
    };

    public static string MobileDevicesPcSuffix => Lang switch
    {
        "ko" => "PC 동기화",
        "zh" => "电脑同步",
        "ja" => "PC同期",
        _ => "PC sync"
    };
}
