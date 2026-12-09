# WPF 관제 대시보드 검증

2026-12-05에 Windows, .NET SDK 10.0.401에서 [Issue #62](https://github.com/inhhlee/amr-control-system-demo/issues/62)의 장비 목록, 선택 상세 갱신, 구독 종료를 확인했다. 대상은 `feature/62-wpf-dashboard` 작업본이다.

| 검증 항목 | 실제 결과 |
| --- | --- |
| 기본 실행 | Mock 장비 5대가 표시됐다. AMR-01에서 AMR-02를 선택하자 상세 X가 2 m에서 4 m로 바뀌었다. [실행 화면](dashboard.png) |
| 새 좌표 수신 | 자동시험에서 선택한 AMR_002의 변경을 전달하자 실제 WPF 텍스트가 X 5 m·대기에서 6 m·이동으로 바뀌었다. |
| 상세 관제 전환 | 선택한 AMR-02가 WinForms의 대상 장비로 표시됐다. 상세 창을 닫자 WPF로 돌아왔고 대시보드를 닫자 프로세스가 종료 코드 0으로 끝났다. |
| 구독 종료 | 자동시험에서 공급자의 구독 정리를 지연시켰다. 정리가 끝난 뒤 창이 닫혔고 남은 구독은 0개였다. |
| MQTT 미접속 | 사용하지 않는 로컬 포트로 실행해 재접속 대기, 장비 0대, 위치 수신 대기, 정상 종료를 확인했다. 실제 브로커를 통한 Telemetry 수신은 미검증이다. |

저장소 루트에서 다음 명령으로 빌드와 GUI 자동시험을 재실행할 수 있다. 솔루션 빌드는 경고·오류 0건, GUI 시험은 86건 전부 통과했다.

```powershell
dotnet build AmrControlSystem.slnx
dotnet test tests/Amr.ControlGui.Tests/Amr.ControlGui.Tests.csproj --no-build
```
