"use client";

import * as React from "react";

import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";

type Props = { children: React.ReactNode; fallbackTitle?: string };
type State = { hasError: boolean; message: string };

export class ErrorBoundary extends React.Component<Props, State> {
  state: State = { hasError: false, message: "" };

  static getDerivedStateFromError(error: unknown): State {
    return { hasError: true, message: error instanceof Error ? error.message : "An unexpected error occurred." };
  }

  render() {
    if (this.state.hasError) {
      return (
        <Card className="border-destructive/30">
          <CardHeader>
            <CardTitle>{this.props.fallbackTitle ?? "Something went wrong"}</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            <p className="text-muted-foreground text-sm">The page could not be displayed. Please try again.</p>
            <Button type="button" onClick={() => this.setState({ hasError: false, message: "" })}>Try again</Button>
          </CardContent>
        </Card>
      );
    }
    return this.props.children;
  }
}
