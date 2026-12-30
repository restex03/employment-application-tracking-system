import { useState } from "react";

interface SyncResult {
    success: boolean;
    message?: string;
}

export function useSyncJobPosts() {
    const [loading, setLoading] = useState<boolean>(false);
    const [error, setError] = useState<string | null>(null);
    const [success, setSuccess] = useState<boolean>(false);

    const sync = async (sourceIds?: string[], searchText?: string): Promise<SyncResult> => {
        try {
            setLoading(true);
            setError(null);
            setSuccess(false);

            const body: Record<string, unknown> = {};
            if (sourceIds && sourceIds.length > 0) {
                body.sourceIds = sourceIds;
            }
            if (searchText && searchText.trim()) {
                body.searchText = searchText.trim();
            }

            const response = await fetch("/api/v1/queue-jobs/job-post-syncs", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                },
                body: JSON.stringify(body),
            });

            if (!response.ok) {
                const errorData = await response.json();
                const message = errorData.message || errorData.error || `HTTP error! status: ${response.status}`;
                throw new Error(message);
            }

            const result = await response.json();
            setSuccess(true);

            return {
                success: true,
                message: `Job posts synced successfully. Sync batch ID: ${result.syncBatchId}`,
            };
        } catch (err) {
            const message = err instanceof Error ? err.message : "Failed to sync job posts";
            setError(message);
            setSuccess(false);
            return {
                success: false,
                message,
            };
        } finally {
            setLoading(false);
        }
    };

    const reset = () => {
        setError(null);
        setSuccess(false);
    };

    const clearError = () => {
        setError(null);
    };

    return { sync, loading, error, success, reset, clearError };
}
