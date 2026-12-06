package dev.yaac.android.ui

import android.content.ActivityNotFoundException
import android.content.Intent
import android.net.Uri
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
internal fun HirdNotice() {
    var visible by rememberSaveable { mutableStateOf(true) }
    if (!visible) return
    val context = LocalContext.current
    val address = "https://github.com/lelemm/hird/releases"
    var browserUnavailable by rememberSaveable { mutableStateOf(false) }
    AlertDialog(
        onDismissRequest = { visible = false },
        title = { Text("YAAC agora é HIRD") },
        text = {
            Text(if (browserUnavailable) "Abra $address no navegador." else "Baixe e instale o HIRD para Android.")
        },
        confirmButton = { TextButton(onClick = {
            try {
                context.startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(address)))
            } catch (_: ActivityNotFoundException) {
                browserUnavailable = true
            }
        }) { Text("Baixar HIRD") } },
        dismissButton = { TextButton(onClick = { visible = false }) { Text("Continuar no YAAC") } },
    )
}
