import { createTheme } from "@mui/material/styles";

export const theme = createTheme({
  palette: {
    primary: {
      main: "#111c3a",
      contrastText: "#ffffff",
    },
    secondary: {
      main: "#d5a342",
      contrastText: "#111c3a",
    },
    background: {
      default: "#e0e0e0",
      paper: "#ffffff",
    },
    text: {
      primary: "#2c2c2c",
      secondary: "#6b7280",
    },
  },
  typography: {
    fontFamily: '"Inter", sans-serif',
    h4: { fontFamily: '"Lora", serif', fontWeight: 600 },
    h5: { fontFamily: '"Lora", serif', fontWeight: 600 },
    h6: { fontFamily: '"Lora", serif', fontWeight: 600 },
    subtitle1: { fontFamily: '"Lora", serif', fontWeight: 500 },
  },
  shape: {
    borderRadius: 8,
  },
  components: {
    MuiAppBar: {
      styleOverrides: {
        root: {
          backgroundColor: "#111c3a",
        },
      },
    },
    MuiButton: {
      styleOverrides: {
        root: {
          textTransform: "none",
          fontWeight: 500,
        },
      },
    },
    MuiCard: {
      styleOverrides: {
        root: {
          borderTop: "3px solid #d5a342",
        },
      },
    },
  },
});