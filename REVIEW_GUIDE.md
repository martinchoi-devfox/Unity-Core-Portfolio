# 원본 대응 및 검토 가이드

이 문서는 원본 전체 코드를 공개하지 않고 각 샘플이 어떤 구현에서 출발했는지, 무엇을 재구성했는지 구분합니다. 아래는 코드 리뷰를 위한 설명이며 원본 서비스의 성능 수치나 검증 결과를 주장하지 않습니다.

| 샘플 | 원본 파일명 | 유지한 구조 / 포트폴리오용 보완 |
|---|---|---|
| EventDispatcher | EventDispatcher.cs | 타입별 R3 Subject 및 구독 생명주기 / 인스턴스 범위·Dispose 상태를 명시 |
| AsyncGate | AsyncGate.cs | WebGL PlayerLoop / 일반 플랫폼 SemaphoreSlim 분기 / 취소와 소유권 계약 명시 |
| AddressableDownload | AddressableManager.cs, AddressableLoadCaching.cs | 키 중복 제거, Union 다운로드, 진행률 / 전체 키의 다운로드 크기 조회, 핸들 finally 해제, 실패·취소 검사 |
| AddressableAssetCache | AddressableManager.Resources.cs, AddressableLoadCaching.cs | 키별 핸들 캐시, 배치 프리로드 / 단일 타입 소유권, 실패 재시도, 취소한 호출자와 공유 핸들 분리 |
| AdaptiveCanvasSafeArea | CanvasSafeArea.cs | 저·기준·고 해상도와 Safe Area / 일반화된 해상도 예시, 로그 보간, 화면 안전 영역 교집합 |
| SwipePageResolver | PageLayout.cs | 드래그 속도 평활화 및 방향에 따른 페이지 bias / View와 계산 로직 분리, 정지 후 플릭 차단 |
| NestedVerticalScrollRect | NestedVerticalScrollRect.cs | 드래그 초기화 / 시작 / 진행 / 종료 이벤트 라우팅 / 에디터 구현 제외 및 부모 유효성 검사 |
| AsyncInputValidator | SignUpPopup.cs, InputFormValidation.cs | 동기·비동기 검증 분리, Throttle, Pending, 취소 / 외부 검사 함수 주입, 최신 revision 검증, 오류 상태 분리 |
| AnimationBatchQueue | ChipAnimationQueue.cs | 이동 요청 큐, 동일 그룹 병렬 연출, 취소 시 위치 스냅, 재생 속도 / UI 이동으로 일반화, 명시적인 배치 완료 상태 |
| ReplayClock | TimelineReplayBaseVM.cs | 반응형 시간·진행률, 재생/정지/탐색/배속 / 순수 시간 제어 분리, 프레임 단위 적분으로 배속 전환 연속성 보완 |

**참고:** 원본의 회원가입 중복 확인은 업로드된 버전에서 API 미준비로 비활성화되어 있었습니다. 이 샘플은 외부 검사 함수를 주입하는 검토용 일반화 구현이며, 실제 운영 API 연동 완료를 의미하지 않습니다.

## Unity 검토 시 확인할 시나리오

| 분야 | 확인 사항 |
|---|---|
| 이벤트 | 타입이 다른 이벤트 간 간섭 없음, Dispose 이후 호출 거절, 구독 자동 해제 |
| Gate | 동시에 진입한 작업의 직렬화, 대기 중 취소, finally에서 Release |
| Addressables | 공통 의존성이 있는 키, 이미 다운로드된 에셋, 실패 후 재요청, 유효한 핸들 해제 |
| 에셋 캐시 | 같은 키 동시 요청, 일부 대기자 취소, 배치 프리로드, 소비 객체 정리 후 Dispose |
| UI | 가로/세로 전환, 노치/펀치홀, 극단 화면 비율, 부모 Canvas에 대한 앵커 정규화 |
| 플릭 | 천천히 넘기기, 빠른 플릭, 정지 후 손 놓기, 처음/마지막 페이지 경계 |
| ScrollRect | 세로 드래그는 자식, 가로 드래그는 부모, 부모가 없는 경우 |
| 검증 | 잘못된 입력은 요청 안 함, 연속 입력은 이전 요청 취소, 검사 실패, 늦은 응답 무시, Dispose |
| 애니메이션 | 배치 내부 동시 이동, 다음 배치 직렬 처리, 배속 변경, 건너뛰기, 시간 초과, 강제 종료 |
| 리플레이 | 재생/정지, 위치 탐색, 배속 변경 시 시간 연속성, 진행률 0~1, 종료 처리 |

## 코드 통합 시 주의할 점

- 이벤트, UI, 캐시, 애니메이션 샘플은 Unity 메인 스레드에서 호출하도록 설계했습니다.
- 다운로드 호출의 취소는 대기 중단이며, 실제 Addressables provider의 작업이 계속 진행될 수 있습니다.
- 리소스 캐시의 Dispose는 에셋을 사용하는 객체·대기자의 수명이 종료된 시점에 호출하는 것이 계약입니다.
- Safe Area 샘플은 전체 화면 Canvas의 직접 자식 RectTransform을 대상으로 합니다. 예시 해상도 프로필은 프로젝트 요구사항에 맞춰 구성합니다.
- 입력 검증은 사용자 이름/식별자 등의 검사 함수를 주입하는 구조입니다. 서비스별 정책과 서버 구현은 포함하지 않았습니다.
- ReplayClock은 화면 상태 복원과 데이터 로딩을 포함하지 않습니다. 외부 컨트롤러가 SeekRequested를 사용해 해당 시점의 장면을 구성합니다.
- 설치된 UniTask, DOTween, R3, Addressables 패키지의 버전 및 Unity 빌드 대상에 맞게 확인이 필요합니다.
- 위 시나리오는 **검토 체크리스트**이며 실행을 완료한 테스트 결과가 아닙니다.
