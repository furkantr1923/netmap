; NETMAP — Windows kurulum betiği (NSIS 3)
; Derleme: makensis -DSRC_DIR=<publish klasörü> -DOUT_FILE=<çıktı> installer/netmap.nsi

Unicode true
SetCompressor /SOLID lzma
RequestExecutionLevel user          ; Yönetici yetkisi gerekmez (kullanıcı klasörüne kurar)

!include "MUI2.nsh"

!define APP_NAME      "NETMAP"
!define APP_FULLNAME  "NETMAP - Network Discovery & Analysis"
!define APP_VERSION   "1.0.0"
!define APP_PUBLISHER "Furkan"
!define APP_EXE       "NETMAP.exe"
!define UNINST_KEY    "Software\Microsoft\Windows\CurrentVersion\Uninstall\NETMAP"

!ifndef SRC_DIR
  !define SRC_DIR "..\artifacts\windows\NETMAP"
!endif
!ifndef OUT_FILE
  !define OUT_FILE "..\artifacts\NETMAP-1.0.0-Setup.exe"
!endif

Name "${APP_FULLNAME}"
OutFile "${OUT_FILE}"
InstallDir "$LOCALAPPDATA\Programs\NETMAP"
InstallDirRegKey HKCU "${UNINST_KEY}" "InstallLocation"
BrandingText "NETMAP ${APP_VERSION} · Geliştirici: ${APP_PUBLISHER}"

VIProductVersion "1.0.0.0"
VIAddVersionKey "ProductName" "${APP_NAME}"
VIAddVersionKey "CompanyName" "${APP_PUBLISHER}"
VIAddVersionKey "FileDescription" "${APP_FULLNAME} Kurulumu"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "LegalCopyright" "© 2026 ${APP_PUBLISHER} — Ücretsiz yazılım"

!define MUI_ICON   "..\src\NetMap.Desktop\netmap.ico"
!define MUI_UNICON "..\src\NetMap.Desktop\netmap.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "NETMAP'i başlat"
!define MUI_WELCOMEPAGE_TITLE "NETMAP Kurulumuna Hoş Geldiniz"
!define MUI_WELCOMEPAGE_TEXT "Bu sihirbaz NETMAP ${APP_VERSION} uygulamasını bilgisayarınıza kuracak.$\r$\n$\r$\nNETMAP; bağlı olduğunuz Wi-Fi ağındaki cihazları bulan, ücretsiz ve reklamsız bir ağ keşif aracıdır. Hesap gerektirmez, veri göndermez.$\r$\n$\r$\nDevam etmek için İleri'ye tıklayın."

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Turkish"

Section "NETMAP" SecMain
  SectionIn RO
  SetOutPath "$INSTDIR"
  File /r "${SRC_DIR}\*.*"

  CreateDirectory "$SMPROGRAMS\NETMAP"
  CreateShortcut "$SMPROGRAMS\NETMAP\NETMAP.lnk" "$INSTDIR\${APP_EXE}"
  CreateShortcut "$SMPROGRAMS\NETMAP\NETMAP Kaldır.lnk" "$INSTDIR\Uninstall.exe"
  CreateShortcut "$DESKTOP\NETMAP.lnk" "$INSTDIR\${APP_EXE}"

  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "${APP_FULLNAME}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${UNINST_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  Delete "$DESKTOP\NETMAP.lnk"
  RMDir /r "$SMPROGRAMS\NETMAP"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "${UNINST_KEY}"
SectionEnd
