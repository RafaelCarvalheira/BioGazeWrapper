"""
BioGaze Wrapper for Python.NET Integration
Encapsula as funcionalidades de avaliação de qualidade do BioGaze
para ser chamado facilmente de C# via Python.NET
"""

import os
import sys
import config

# Importa os módulos do BioGaze
from detectors import detect
from landmarks import landmark
from head_pose import headpose
from face_parser import parserModel
from emotion_recognizer import emotion_detector
from image_quality import qualitychecker
from gaze_estimation import gaze_estimator


class BioGazeEvaluator:
    """
    Singleton que inicializa os modelos uma única vez
    e fornece método de avaliação de imagem individual
    """
    _instance = None
    _initialized = False

    def __new__(cls):
        if cls._instance is None:
            cls._instance = super(BioGazeEvaluator, cls).__new__(cls)
        return cls._instance

    def __init__(self):
        if not BioGazeEvaluator._initialized:
            print("[BioGaze] Inicializando modelos...")
            self.detector = detect.FaceDetector()
            self.landmark_recognizer = landmark.LandmarkRecognizer()
            self.pose_estimator = headpose.HeadposeEstimator()
            self.face_parser = parserModel.FaceParser()
            self.emotion_recognizer = emotion_detector.EmotionDetector()
            self.quality_checker = qualitychecker.QualityChecker()
            self.gaze_model = gaze_estimator.GazeEstimator()
            print("[BioGaze] Modelos inicializados com sucesso!")
            BioGazeEvaluator._initialized = True

    def avaliar_imagem(self, image_path):
        """
        Avalia uma única imagem e retorna dicionário com resultados das 14 features

        Args:
            image_path (str): Caminho completo para a imagem

        Returns:
            dict: Dicionário com 14 features (1 = passou, 0 = falhou, -1 = não avaliado)
                  Chaves: head_without_covering, eyes_open, no_sunglasses, no_posterization,
                         gaze_in_camera, neutral_expression, in_focus, correct_exposure,
                         no_makeup, no_pixelation, frontal_pose, correct_saturation,
                         uniform_background, uniform_face_lighting
        """
        # Inicializa resultado com todas features em -1 (não avaliado)
        resultado = {
            "head_without_covering": -1,
            "eyes_open": -1,
            "no_sunglasses": -1,
            "no_posterization": -1,
            "gaze_in_camera": -1,
            "neutral_expression": -1,
            "in_focus": -1,
            "correct_exposure": -1,
            "no_makeup": -1,
            "no_pixelation": -1,
            "frontal_pose": -1,
            "correct_saturation": -1,
            "uniform_background": -1,
            "uniform_face_lighting": -1
        }

        try:
            # Verifica se arquivo existe
            if not os.path.exists(image_path):
                raise FileNotFoundError(f"Imagem não encontrada: {image_path}")

            # 1. DETECÇÃO DE FACE E EXPOSIÇÃO
            faces_detected, correct_exposure = self.detector.detector_analysis(image_path)

            # Se não detectou exatamente uma face, retorna resultado parcial
            if faces_detected != config.MAX_FACES:
                resultado["correct_exposure"] = 1 if correct_exposure else 0
                return resultado

            resultado["correct_exposure"] = 1 if correct_exposure else 0

            # 2. HEAD POSE ESTIMATION
            pitch, yaw, roll = self.pose_estimator.get_headpose_values(image_path)

            frontal_pose = True
            if yaw < config.MIN_YAW or yaw > config.MAX_YAW:
                frontal_pose = False
            if pitch < config.MIN_PITCH or pitch > config.MAX_PITCH:
                frontal_pose = False
            if roll < config.MIN_ROLL or roll > config.MAX_ROLL:
                frontal_pose = False

            resultado["frontal_pose"] = 1 if frontal_pose else 0

            # 3. FACE PARSER ANALYSIS
            has_hat, color_saturation, has_glasses, head_not_contained, chin_not_contained, \
            shoulder_check, uniform_illumination, homogeneous_background, has_sunglasses = \
                self.face_parser.parser_analysis(image_path)

            resultado["head_without_covering"] = 0 if has_hat else 1
            resultado["correct_saturation"] = 0 if color_saturation else 1
            resultado["no_sunglasses"] = 0 if (has_glasses and has_sunglasses) else 1
            resultado["uniform_background"] = 1 if homogeneous_background else 0
            resultado["uniform_face_lighting"] = 1 if uniform_illumination else 0

            # Shoulder check também afeta frontal_pose
            if not shoulder_check:
                resultado["frontal_pose"] = 0

            # 4. LANDMARK ANALYSIS
            inter_eye_distance, eyes_open, mouth_open, m_h, m_v, uniform_luminosity, \
            image_height, image_width, has_makeup = \
                self.landmark_recognizer.landmark_analysis(image_path)

            eyes_open_compliant = eyes_open >= config.EYES_THRESHOLD
            resultado["eyes_open"] = 1 if eyes_open_compliant else 0
            resultado["no_makeup"] = 0 if has_makeup else 1

            # Uniform face lighting também considera luminosity
            if not uniform_luminosity:
                resultado["uniform_face_lighting"] = 0

            # 5. EMOTION RECOGNITION
            neutral_expression = self.emotion_recognizer.check_neutral_expression(image_path)
            resultado["neutral_expression"] = 1 if neutral_expression else 0

            # 6. GAZE ESTIMATION
            gaze_in_camera = self.gaze_model.calculate_gaze(image_path)
            resultado["gaze_in_camera"] = 1 if gaze_in_camera else 0

            # 7. IMAGE QUALITY CHECKS
            is_posterized = self.quality_checker.is_posterized(image_path)
            is_pixelated = self.quality_checker.is_pixelated(image_path)
            out_of_focus = self.quality_checker.is_out_of_focus(image_path)

            resultado["no_posterization"] = 0 if is_posterized else 1
            resultado["no_pixelation"] = 0 if is_pixelated else 1
            resultado["in_focus"] = 0 if out_of_focus else 1

            return resultado

        except Exception as e:
            print(f"[ERRO] Falha ao avaliar {image_path}: {str(e)}")
            # Retorna resultado com todas features em -1 (erro)
            return resultado


# Instância global (singleton)
_evaluator = None


def inicializar():
    """
    Inicializa o avaliador BioGaze (singleton)
    Deve ser chamado uma vez antes de avaliar imagens
    """
    global _evaluator
    if _evaluator is None:
        _evaluator = BioGazeEvaluator()
    return True


def avaliar_imagem(image_path):
    """
    Função de conveniência para avaliar uma imagem
    Inicializa automaticamente se necessário

    Args:
        image_path (str): Caminho completo para a imagem

    Returns:
        dict: Dicionário com resultados das 14 features
    """
    global _evaluator
    if _evaluator is None:
        inicializar()

    return _evaluator.avaliar_imagem(image_path)


def obter_features():
    """
    Retorna lista com nomes de todas as features avaliadas

    Returns:
        list: Lista de strings com nomes das features
    """
    return [
        "head_without_covering",
        "eyes_open",
        "no_sunglasses",
        "no_posterization",
        "gaze_in_camera",
        "neutral_expression",
        "in_focus",
        "correct_exposure",
        "no_makeup",
        "no_pixelation",
        "frontal_pose",
        "correct_saturation",
        "uniform_background",
        "uniform_face_lighting"
    ]


# Teste standalone (opcional)
if __name__ == "__main__":
    if len(sys.argv) < 2:
        print("Uso: python biogaze_wrapper.py <caminho_imagem>")
        sys.exit(1)

    image_path = sys.argv[1]
    print(f"\n[Teste] Avaliando imagem: {image_path}\n")

    resultado = avaliar_imagem(image_path)

    print("\n[Resultados]")
    print("-" * 50)
    for feature, valor in resultado.items():
        status = "PASSOU" if valor == 1 else ("FALHOU" if valor == 0 else "NÃO AVALIADO")
        print(f"{feature:30} : {status}")
    print("-" * 50)

    total_avaliadas = sum(1 for v in resultado.values() if v != -1)
    total_passou = sum(1 for v in resultado.values() if v == 1)

    print(f"\nTotal features avaliadas: {total_avaliadas}/14")
    print(f"Features aprovadas: {total_passou}/{total_avaliadas}")

    aprovada = all(v == 1 for v in resultado.values() if v != -1)
    print(f"\nImagem {'APROVADA' if aprovada else 'REJEITADA'}")
