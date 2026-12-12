"use client";

import { Button } from "@/components/ui/button";

export default function GlobalError({ reset }: { error: Error & { digest?: string }; reset: () => void }) {
  return (
    <html lang="en">
      <body>
        <div className="mx-auto flex max-w-lg flex-col items-center gap-4 py-16 text-center">
          <h2 className="text-xl font-semibold">Unexpected error</h2>
          <p>The app could not be loaded. Please try again.</p>
          <Button onClick={reset}>Try again</Button>
        </div>
      </body>
    </html>
  );
}
