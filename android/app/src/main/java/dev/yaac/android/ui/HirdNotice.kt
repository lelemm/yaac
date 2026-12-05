package dev.yaac.android.ui

import android.content.ActivityNotFoundException
import android.content.Intent
import android.net.Uri
import android.os.Build
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.platform.LocalContext

@Composable
internal fun HirdNotice(migrate: (() -> Unit)?, status: String?) {
    var visible by rememberSaveable { mutableStateOf(true) }
    if (!visible) return
    val context = LocalContext.current
    val supported = "arm64-v8a" in Build.SUPPORTED_ABIS
    val address = "https://github.com/lelemm/hird/releases"
    var browserUnavailable by rememberSaveable { mutableStateOf(false) }
    AlertDialog(
        onDismissRequest = { visible = false },
        title = { Text("YAAC agora é HIRD") },
        text = { androidx.compose.foundation.layout.Column {
            Text(when {
            browserUnavailable -> "Abra $address no navegador para consultar as versões."
            supported -> "Atualize já. Baixe o APK hird-android na release do HIRD e abra-o para instalar. O HIRD aparece como outro aplicativo. A migração do serviço é feita na máquina do hub. Mantenha o YAAC para acessar seus rascunhos locais."
            else -> "O APK do HIRD é para Android ARM64. Este aparelho usa outra arquitetura. Você pode continuar no YAAC e consultar as próximas versões."
            })
            if (migrate != null) {
                TextButton(onClick = migrate) { Text(when { status == null -> "Migrar hub e alvos"; status.lineSequence().any { it.startsWith("Falhou:") } -> "Tentar migrar novamente"; else -> "Consultar progresso" }) }
            }
            if (status != null) {
                Text(status)
                if (status.contains("cannot identify this WSL distribution") ||
                    status.contains("HIRD already has a profile or an unfinished import") ||
                    status.contains("unknown variant `installedByYaac`")) {
                    Text("Atualize o YAAC do hub para o build 1096 ou posterior antes de tentar novamente. No Windows com hub em WSL, confira se ambos foram atualizados.")
                }
            }
        } },
        confirmButton = { TextButton(onClick = {
            try {
                context.startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(address)))
            } catch (_: ActivityNotFoundException) {
                browserUnavailable = true
            }
        }) { Text(if (supported) "Abrir downloads" else "Consultar versões") } },
        dismissButton = { TextButton(onClick = { visible = false }) { Text("Continuar no YAAC") } },
    )
}
