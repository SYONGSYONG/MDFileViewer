using System.Security;
using MDFileViewer.Core.Abstractions;

namespace MDFileViewer.Core.Services;

/// <summary>
/// md 파일(<see cref="AppConstants.MarkdownExtensions"/>)을 두 번 눌렀을 때 이 앱으로 열리도록 현재 사용자에게 연결을 등록·해제한다
/// (01 F-46, 02 §8.5). 앱이 쓴 값만 지우고, 등록하기 전의 기본값은 해제할 때 되돌린다.
/// </summary>
/// <remarks>
/// Windows는 기본 앱을 사용자가 고르게 한다(Microsoft "Default Programs" 문서). 사용자가 이미 다른 앱을 골라 두었으면 이 등록이
/// 그 선택을 바꾸지 못할 수 있다 — 그때는 "연결 프로그램" 목록에서 이 앱을 고르면 된다.
/// </remarks>
public sealed class FileAssociationService(IRegistryAccess registry)
{
    private const string ProgId = AppConstants.MarkdownProgId;
    private const string DefaultIconKey = ProgId + @"\DefaultIcon";
    private const string OpenCommandKey = ProgId + @"\shell\open\command";

    // 등록 전에 확장자의 기본값이던 ProgID를 확장자 이름으로 적어 둔다. 앱의 키 아래라 해제할 때 함께 지워진다
    private const string PreviousDefaultsKey = ProgId + @"\PreviousDefaults";
    private const string OpenWithProgIdsSubKey = @"\OpenWithProgids";
    private const string FileArgument = "%1";
    private const char Quote = '"';

    /// <summary>
    /// 처음 등록하다 중간에 실패하면 쓴 것을 되돌리고 예외를 다시 던진다 — 열 명령이 없는 연결이 남으면 md 파일이 열리지 않는다.
    /// 이미 등록된 연결 위에 다시 등록하다(덮어 설치) 실패했으면 되돌리지 않는다 — 되돌리면 잘 되던 연결까지 지운다.
    /// </summary>
    /// <exception cref="IOException">등록에 실패했고 되돌리는 것도 실패했다. 두 실패는 안쪽 <see cref="AggregateException"/>에 있다.</exception>
    public void Register(string exePath)
    {
        var wasRegistered = registry.GetValue(OpenCommandKey, name: null) is not null;
        try
        {
            registry.SetValue(ProgId, name: null, AppConstants.MarkdownTypeName);
            registry.SetValue(DefaultIconKey, name: null, $"{exePath},0");
            registry.SetValue(OpenCommandKey, name: null, $"{Quote}{exePath}{Quote} {Quote}{FileArgument}{Quote}");
            foreach (var extension in AppConstants.MarkdownExtensions)
            {
                LinkExtension(extension);
            }
        }
        catch (Exception original) when (!wasRegistered)
        {
            RollBack(original);
            throw;
        }
    }

    // 되돌리다 난 예외를 그대로 내보내면 원래 실패(왜 등록하지 못했는지)가 가려진다 — 둘을 묶어 알린다
    private void RollBack(Exception original)
    {
        try
        {
            Unregister();
        }
        catch (Exception rollback) when (rollback is UnauthorizedAccessException or SecurityException or IOException)
        {
            throw new IOException("md 파일 연결을 등록하지 못했고, 쓴 값을 되돌리는 것도 실패했습니다.", new AggregateException(original, rollback));
        }
    }

    public void Unregister()
    {
        foreach (var extension in AppConstants.MarkdownExtensions)
        {
            UnlinkExtension(extension);
        }

        registry.DeleteTree(ProgId);
    }

    private void LinkExtension(string extension)
    {
        // 이미 이 앱이면 건드리지 않는다 — 덮어 설치가 다시 등록할 때 처음 적어 둔 이전 기본값을 자기 이름으로 덮지 않게
        var current = registry.GetValue(extension, name: null);
        if (string.IsNullOrEmpty(current))
        {
            // 지금은 기본값이 없다. 예전 등록 때 적어 둔 값이 남아 있으면 해제할 때 사용자가 지운 연결을 되살리게 된다
            registry.DeleteValue(PreviousDefaultsKey, extension);
        }
        else if (!IsOwn(current))
        {
            registry.SetValue(PreviousDefaultsKey, extension, current);
        }

        // 값 이름이 ProgID이고 데이터는 빈 문자열이다 (Microsoft "Open With" 문서의 형식)
        registry.SetValue(extension + OpenWithProgIdsSubKey, ProgId, string.Empty);
        registry.SetValue(extension, name: null, ProgId);
    }

    private void UnlinkExtension(string extension)
    {
        // 등록한 뒤 다른 앱이 기본값을 가져갔으면 그 값은 건드리지 않는다
        if (IsOwn(registry.GetValue(extension, name: null)))
        {
            if (registry.GetValue(PreviousDefaultsKey, extension) is { Length: > 0 } previous)
            {
                registry.SetValue(extension, name: null, previous);
            }
            else
            {
                registry.DeleteValue(extension, name: null);
            }
        }

        registry.DeleteValue(extension + OpenWithProgIdsSubKey, ProgId);
    }

    private static bool IsOwn(string? progId) => string.Equals(progId, ProgId, StringComparison.OrdinalIgnoreCase);
}
