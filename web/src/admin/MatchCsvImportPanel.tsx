import { useId, useState, type ChangeEvent } from 'react';
import { getErrorMessage } from '../api/errorMessages';
import { Alert } from '../components/Alert';
import { Button } from '../components/Button';
import { Card } from '../components/Card';
import { Table } from '../components/Table';
import { TextField } from '../components/TextField';
import { formatMatchKickoff } from '../lib/formatDate';
import {
  useImportMatchesCsv,
  type AdminMatchdayItem,
  type ImportMatchesCsvResult,
} from './matchesApi';
import styles from './MatchCsvImportPanel.module.css';

type MatchCsvImportPanelProps = {
  competitionId: string;
  matchdays: AdminMatchdayItem[];
  defaultMatchdayId: string | null;
  onImported: (matchdayId: string) => void;
  onClose: () => void;
};

type TargetMode = 'existing' | 'new-numbered' | 'new-special';

export function MatchCsvImportPanel({
  competitionId,
  matchdays,
  defaultMatchdayId,
  onImported,
  onClose,
}: MatchCsvImportPanelProps) {
  const importCsv = useImportMatchesCsv(competitionId);
  const modeId = useId();
  const matchdaySelectId = useId();
  const fileId = useId();
  const textareaId = useId();

  const [targetMode, setTargetMode] = useState<TargetMode>(
    matchdays.length > 0 ? 'existing' : 'new-numbered',
  );
  const [selectedMatchdayId, setSelectedMatchdayId] = useState<string>(
    defaultMatchdayId ?? matchdays[0]?.id ?? '',
  );
  const [specialName, setSpecialName] = useState('');
  const [csvContent, setCsvContent] = useState('');
  const [preview, setPreview] = useState<ImportMatchesCsvResult | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  function handleFileChange(e: ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) {
      return;
    }
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string') {
        setCsvContent(reader.result);
        setPreview(null);
        setErrorMessage(null);
      }
    };
    reader.readAsText(file, 'utf-8');
  }

  function buildPayload(dryRun: boolean) {
    // JS getTimezoneOffset returns minutes behind UTC (e.g. +360 for UTC-6); negate for ISO offset.
    const utcOffsetMinutes = -new Date().getTimezoneOffset();
    return {
      csvContent,
      matchdayId: targetMode === 'existing' ? selectedMatchdayId || null : null,
      createNewMatchday: targetMode !== 'existing',
      specialMatchdayName:
        targetMode === 'new-special' ? specialName.trim() : null,
      utcOffsetMinutes,
      dryRun,
    };
  }

  function handlePreview() {
    setErrorMessage(null);
    setPreview(null);
    if (!csvContent.trim()) {
      setErrorMessage('Carga un archivo CSV o pega las filas primero.');
      return;
    }
    importCsv.mutate(buildPayload(true), {
      onSuccess: (res) => setPreview(res),
      onError: (err) => setErrorMessage(getErrorMessage(err).description),
    });
  }

  function handleCommit() {
    setErrorMessage(null);
    importCsv.mutate(buildPayload(false), {
      onSuccess: (res) => {
        if (res.imported && res.matchdayId) {
          onImported(res.matchdayId);
        }
      },
      onError: (err) => setErrorMessage(getErrorMessage(err).description),
    });
  }

  const canImport =
    Boolean(preview) &&
    !preview!.hasErrors &&
    preview!.rows.length > 0 &&
    (targetMode !== 'new-special' || specialName.trim().length > 0);

  return (
    <Card as="section" aria-label="Importar partidos desde CSV">
      <div className={styles.panel}>
        <div className={styles.header}>
          <div>
            <h2 className={styles.title}>Importar partidos desde CSV</h2>
            <p className={styles.hint}>
              Una jornada a la vez. Formato por fila:{' '}
              <code>LOCAL,VISITANTE,AAAA-MM-DD HH:mm</code> (hora local de tu
              navegador).
            </p>
          </div>
          <Button variant="secondary" onClick={onClose}>
            Cerrar
          </Button>
        </div>

        <div className={styles.row}>
          <div className={styles.field}>
            <label htmlFor={modeId} className={styles.label}>
              Destino de la jornada
            </label>
            <select
              id={modeId}
              className={styles.select}
              value={targetMode}
              onChange={(e) => setTargetMode(e.target.value as TargetMode)}
            >
              {matchdays.length > 0 && (
                <option value="existing">Jornada existente</option>
              )}
              <option value="new-numbered">Nueva jornada numerada</option>
              <option value="new-special">Nueva jornada especial</option>
            </select>
          </div>

          {targetMode === 'existing' && (
            <div className={styles.field}>
              <label htmlFor={matchdaySelectId} className={styles.label}>
                Jornada
              </label>
              <select
                id={matchdaySelectId}
                className={styles.select}
                value={selectedMatchdayId}
                onChange={(e) => setSelectedMatchdayId(e.target.value)}
              >
                {matchdays.map((md) => (
                  <option key={md.id} value={md.id}>
                    {md.name}
                  </option>
                ))}
              </select>
            </div>
          )}

          {targetMode === 'new-special' && (
            <div className={styles.field}>
              <TextField
                label="Nombre de la jornada especial"
                value={specialName}
                onChange={(e) => setSpecialName(e.target.value)}
                placeholder="Ej. Semifinal"
              />
            </div>
          )}
        </div>

        <div className={styles.field}>
          <label htmlFor={fileId} className={styles.label}>
            Archivo CSV (opcional)
          </label>
          <input
            id={fileId}
            type="file"
            accept=".csv,text/csv"
            onChange={handleFileChange}
            className={styles.fileInput}
          />
        </div>

        <div className={styles.field}>
          <label htmlFor={textareaId} className={styles.label}>
            Contenido CSV
          </label>
          <textarea
            id={textareaId}
            rows={5}
            className={styles.textarea}
            value={csvContent}
            onChange={(e) => {
              setCsvContent(e.target.value);
              setPreview(null);
            }}
            placeholder={'local,visitante,fecha\nSAP,ALA,2026-10-25 19:00'}
          />
        </div>

        {errorMessage && (
          <Alert tone="danger" title="Error en la importación">
            {errorMessage}
          </Alert>
        )}

        <div className={styles.actions}>
          <Button
            variant="secondary"
            isLoading={importCsv.isPending && !canImport}
            onClick={handlePreview}
          >
            Validar vista previa
          </Button>
          {canImport && (
            <Button
              variant="primary"
              isLoading={importCsv.isPending}
              onClick={handleCommit}
            >
              Importar {preview!.rows.length}{' '}
              {preview!.rows.length === 1 ? 'partido' : 'partidos'}
            </Button>
          )}
        </div>

        {preview && (
          <div className={styles.previewBox}>
            {preview.hasErrors ? (
              <Alert
                tone="danger"
                title="Hay filas con errores; no se guardará nada hasta corregirlas"
              >
                Revisa los detalles por fila y vuelve a validar.
              </Alert>
            ) : (
              <Alert tone="success" title="Vista previa lista para importar">
                Todas las filas ({preview.rows.length}) son válidas.
              </Alert>
            )}

            {preview.rows.length > 0 && (
              <Table caption="Vista previa de partidos CSV">
                <thead>
                  <tr>
                    <th scope="col">Línea</th>
                    <th scope="col">Local</th>
                    <th scope="col">Visitante</th>
                    <th scope="col">Inicio</th>
                    <th scope="col">Estado</th>
                  </tr>
                </thead>
                <tbody>
                  {preview.rows.map((row) => (
                    <tr key={row.lineNumber}>
                      <td>{row.lineNumber}</td>
                      <td>
                        {row.homeTeamName
                          ? `${row.homeCode} (${row.homeTeamName})`
                          : row.homeCode}
                      </td>
                      <td>
                        {row.awayTeamName
                          ? `${row.awayCode} (${row.awayTeamName})`
                          : row.awayCode}
                      </td>
                      <td>
                        {row.kickoffAtUtc
                          ? formatMatchKickoff(row.kickoffAtUtc)
                          : row.rawKickoff}
                      </td>
                      <td>
                        {row.error ? (
                          <span className={styles.rowError}>{row.error}</span>
                        ) : (
                          <span className={styles.rowOk}>Válido</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </Table>
            )}
          </div>
        )}
      </div>
    </Card>
  );
}
